using Microsoft.Extensions.Logging;
using SPLA.Domain.Interfaces;
using SPLA.Domain.Llm;
using SPLA.Domain.Models;
using SPLA.Domain.Settings;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SPLA.LLM.OpenAiCompat;

public sealed partial class OpenAiCompatibleClient : ILlmClient, ITokenUsageReporter
{
    /// <summary>LM Studio's OpenAI-compatible endpoint returns a <c>usage</c> block, so real
    /// prompt/completion counts are available (see <see cref="ITokenUsageReporter"/>).</summary>
    public bool SupportsUsage => true;

    private readonly HttpClient _httpClient;
    private readonly JsonSerializerOptions _jsonOptions;
    private readonly ILogger<OpenAiCompatibleClient> _logger;
    private readonly IOpenAiCompatProfile _profile;

    /// <param name="profile">Provider dialect. Omitted = plain OpenAI-compatible, which is what
    /// LM Studio, vLLM and OpenAI all speak. One class serves the whole family because the wire
    /// format really is the same; the differences are small enough to be data.</param>
    public OpenAiCompatibleClient(HttpClient httpClient, ILogger<OpenAiCompatibleClient> logger, IOpenAiCompatProfile? profile = null)
    {
        _httpClient = httpClient;
        _logger = logger;
        _profile = profile ?? PlainOpenAiCompatProfile.Instance;
        _jsonOptions = new JsonSerializerOptions
        {
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };
    }

    public async Task<List<string>> GetModelsAsync(string baseUrl, string apiKey = "lm-studio", CancellationToken cancellationToken = default)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, BuildEndpointUri(baseUrl, "models"));
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);

        var response = await _httpClient.SendAsync(request, cancellationToken);
        await EnsureSuccessWithBodyAsync(response, cancellationToken);

        var json = await response.Content.ReadAsStringAsync(cancellationToken);
        using var doc = JsonDocument.Parse(json);
        
        var models = new List<string>();
        if (doc.RootElement.TryGetProperty("data", out var dataArray) && dataArray.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in dataArray.EnumerateArray())
            {
                if (item.TryGetProperty("id", out var idElement))
                {
                    var id = idElement.GetString();
                    if (!string.IsNullOrEmpty(id)) models.Add(id);
                }
            }
        }
        
        return models;
    }

    /// <summary>
    /// The pipeline's terminal step: one call, one model. Streaming is decided by the sinks on the
    /// context, not by picking a different method — the non-streaming case is simply both sinks null.
    /// </summary>
    public async Task<LlmTurnResult> InvokeAsync(LlmTurnContext ctx, CancellationToken ct = default)
    {
        var (message, modelReported, signals, reportedUsage) = await SendMessageStreamFullAsync(
            ctx.Messages, ctx.Settings, ctx.Tools, ctx.OnDelta, ct, ctx.OnReasoning);

        // Raw counters keyed by their wire names: the accounting layer classifies them against the
        // token-kind dictionary, so a counter this build has never seen is still carried, not lost.
        var usage = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
        if (message.PromptTokens is int prompt) usage["prompt_tokens"] = prompt;
        if (message.CompletionTokens is int completion) usage["completion_tokens"] = completion;
        foreach (var (key, value) in reportedUsage) usage[key] = value;

        return new LlmTurnResult
        {
            Message       = message,
            // What the server says answered — falls back to the requested name only when the
            // provider reported nothing at all.
            ModelReported = modelReported ?? ctx.Settings.ModelName,
            RawUsage      = usage,
            Signals       = signals,
            Status        = usage.Count > 0 ? LlmTurnStatus.Ok : LlmTurnStatus.UsageMissing
        };
    }

    /// <summary>
    /// Streams a chat request, invoking <paramref name="onDelta"/> for each text chunk and
    /// <paramref name="onReasoning"/> for each reasoning chunk as they arrive, and returns the fully
    /// assembled message (including tool_calls and reasoning) when the stream finishes.
    /// </summary>
    private async Task<(ChatMessage Message, string? ModelReported, IReadOnlyList<ProviderFact> Signals, IReadOnlyDictionary<string, long> ReportedUsage)> SendMessageStreamFullAsync(
        IEnumerable<ChatMessage> messages,
        LLMSettings settings,
        IEnumerable<ToolDefinition>? tools,
        Func<string, Task>? onDelta,
        CancellationToken cancellationToken = default,
        Func<string, Task>? onReasoning = null)
    {
        var (request, reasoningFact) = CreateRequestMessage(messages, settings, tools, stream: true);
        using var response = await SendWithConnectivityAsync(request, settings.BaseUrl, cancellationToken);
        await EnsureSuccessWithBodyAsync(response, cancellationToken);

        // Read before the body: headers are available immediately, and this costs nothing.
        var signals = RateLimitSignals.From(response.Headers).Append(reasoningFact).ToList();

        using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var reader = new StreamReader(stream);

        var contentBuilder = new StringBuilder();
        var reasoningBuilder = new StringBuilder();
        // tool_calls accumulator: index → (id, type, name, arguments)
        var toolCallsById = new Dictionary<int, ToolCallAccumulator>();
        int? promptTokens = null;
        int? completionTokens = null;
        var reportedUsage = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
        string? finishReason = null;
        string? modelReported = null;

        string? line;
        while ((line = await reader.ReadLineAsync(cancellationToken)) != null)
        {
            if (string.IsNullOrWhiteSpace(line)) continue;
            if (!line.StartsWith("data: ")) continue;

            var data = line.Substring(6).Trim();
            if (data == "[DONE]") break;

            OpenAIStreamResponse? chunk;
            try
            {
                chunk = JsonSerializer.Deserialize<OpenAIStreamResponse>(data, _jsonOptions);
            }
            catch (JsonException)
            {
                // malformed SSE chunk — skip
                continue;
            }

            // Every chunk repeats the resolved model name; the first one that carries it wins.
            // This is what "model: auto" actually turned into — see LlmTurnResult.ModelReported.
            if (modelReported == null && !string.IsNullOrEmpty(chunk?.Model))
                modelReported = chunk.Model;

            // The final usage chunk from LM Studio arrives with choices:[] (empty) and only
            // the usage field populated. Must capture it BEFORE the choice==null guard below.
            if (chunk?.Usage != null)
            {
                promptTokens    = chunk.Usage.PromptTokens;
                completionTokens = chunk.Usage.CompletionTokens;
                if (chunk.Usage.PromptTokensDetails is { } details)
                    foreach (var (key, value) in details)
                        if (value.ValueKind == JsonValueKind.Number && value.TryGetInt64(out var tokens))
                            reportedUsage[key] = tokens;
            }

            var choice = chunk?.Choices?.FirstOrDefault();
            if (choice == null) continue;

            if (!string.IsNullOrEmpty(choice.FinishReason))
                finishReason = choice.FinishReason;

            var delta = choice.Delta;
            if (delta == null) continue;

            // --- Reasoning delta (OpenAI reasoning_content / reasoning) ---
            var reasoningChunk = delta.ReasoningText;
            if (!string.IsNullOrEmpty(reasoningChunk))
            {
                reasoningBuilder.Append(reasoningChunk);
                if (onReasoning != null)
                    await onReasoning(reasoningChunk);
            }

            // --- Text delta ---
            if (!string.IsNullOrEmpty(delta.Content))
            {
                contentBuilder.Append(delta.Content);
                if (onDelta != null)
                    await onDelta(delta.Content);
            }

            // --- Tool-call deltas ---
            if (delta.ToolCalls != null)
            {
                foreach (var tc in delta.ToolCalls)
                {
                    var idx = tc.Index;
                    if (!toolCallsById.TryGetValue(idx, out var acc))
                    {
                        acc = new ToolCallAccumulator();
                        toolCallsById[idx] = acc;
                    }

                    if (!string.IsNullOrEmpty(tc.Id))       acc.Id   = tc.Id;
                    if (!string.IsNullOrEmpty(tc.Type))      acc.Type = tc.Type;
                    if (tc.Function != null)
                    {
                        if (!string.IsNullOrEmpty(tc.Function.Name))
                            acc.Name = tc.Function.Name;
                        if (tc.Function.Arguments != null)
                            acc.Arguments.Append(tc.Function.Arguments);
                    }
                }
            }
        }

        // Log raw turn summary for diagnosing finish_reason / tool_call anomalies.
        _logger.LogDebug(
            "LLM turn complete — finish_reason={FinishReason} tool_calls={ToolCallCount} content_len={ContentLen} reasoning_len={ReasoningLen}",
            finishReason ?? "null",
            toolCallsById.Count,
            contentBuilder.Length,
            reasoningBuilder.Length);

        if (finishReason == "stop" && toolCallsById.Count == 0 && contentBuilder.Length > 0)
        {
            // Model stopped with text only — check if it contains XML-style tool call syntax
            // that should have been a real tool call (known issue with some local models).
            var rawContent = contentBuilder.ToString();
            if (rawContent.Contains("<tool_call>", StringComparison.OrdinalIgnoreCase) ||
                rawContent.Contains("<function=", StringComparison.OrdinalIgnoreCase))
            {
                _logger.LogWarning(
                    "Model returned finish_reason=stop with tool-call-like syntax in content instead of tool_calls field. " +
                    "This is a model behaviour issue — the tool was NOT executed. Content snippet: {Snippet}",
                    rawContent.Length > 300 ? rawContent[..300] + "…" : rawContent);
            }
        }

        // Assemble final ChatMessage
        List<ToolCall>? toolCalls = null;
        if (toolCallsById.Count > 0)
        {
            toolCalls = toolCallsById
                .OrderBy(kv => kv.Key)
                .Select(kv => new ToolCall
                {
                    Id       = kv.Value.Id,
                    Type     = string.IsNullOrEmpty(kv.Value.Type) ? "function" : kv.Value.Type,
                    Function = new FunctionCall
                    {
                        Name      = kv.Value.Name,
                        Arguments = kv.Value.Arguments.ToString()
                    }
                }).ToList();
        }

        // Reasoning may arrive either as a dedicated channel (reasoning_content) or inline
        // as <think>...</think> in the content; reconcile both into a single field.
        var (finalContent, inlineReasoning) = SplitReasoning(contentBuilder.ToString(), reasoningBuilder.ToString());

        return (new ChatMessage
        {
            Role             = ChatRole.Assistant,
            Content          = finalContent,
            Reasoning        = inlineReasoning,
            ToolCalls        = toolCalls,
            PromptTokens     = promptTokens,
            CompletionTokens = completionTokens
        }, modelReported, signals, reportedUsage);
    }

    /// <summary>
    /// Reconciles reasoning that may come from a dedicated channel and/or inline
    /// <c>&lt;think&gt;...&lt;/think&gt;</c> tags embedded in the content. Returns the cleaned
    /// content (tags removed) and the combined reasoning text (null when empty).
    /// </summary>
    private static (string Content, string? Reasoning) SplitReasoning(string content, string? channelReasoning)
    {
        content ??= string.Empty;
        var reasoningParts = new List<string>();
        if (!string.IsNullOrWhiteSpace(channelReasoning))
            reasoningParts.Add(channelReasoning.Trim());

        if (content.Contains("<think>", StringComparison.OrdinalIgnoreCase))
        {
            var matches = System.Text.RegularExpressions.Regex.Matches(
                content, "<think>(.*?)</think>",
                System.Text.RegularExpressions.RegexOptions.Singleline |
                System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            foreach (System.Text.RegularExpressions.Match m in matches)
            {
                var inner = m.Groups[1].Value.Trim();
                if (!string.IsNullOrEmpty(inner)) reasoningParts.Add(inner);
            }

            // Strip the think blocks (and any unterminated trailing one) from the visible content.
            content = System.Text.RegularExpressions.Regex.Replace(
                content, "<think>.*?</think>",
                string.Empty,
                System.Text.RegularExpressions.RegexOptions.Singleline |
                System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            content = System.Text.RegularExpressions.Regex.Replace(
                content, "<think>.*$",
                string.Empty,
                System.Text.RegularExpressions.RegexOptions.Singleline |
                System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            content = content.Trim();
        }

        var reasoning = reasoningParts.Count > 0 ? string.Join("\n\n", reasoningParts) : null;
        return (content, reasoning);
    }

    /// <summary>
    /// Builds the request, and reports what the reasoning lever actually became on the wire.
    /// <para>
    /// The second half exists because the requested level and the sent level are different facts:
    /// <see cref="IOpenAiCompatProfile.ShapeReasoning"/> is free to send nothing at all for a model
    /// that never declared a lever, and a run report that echoed the request back would be claiming
    /// something that did not happen. Observed as a payload diff rather than by asking the profile,
    /// so a dialect this build has never seen is still reported correctly.
    /// </para>
    /// </summary>
    private (HttpRequestMessage Request, ProviderFact Reasoning) CreateRequestMessage(IEnumerable<ChatMessage> messages, LLMSettings settings, IEnumerable<ToolDefinition>? tools, bool stream)
    {
        var payload = new Dictionary<string, object>
        {
            ["model"] = settings.ModelName,
            ["temperature"] = settings.Temperature,
            ["stream"] = stream,
            ["presence_penalty"]  = settings.PresencePenalty,
            ["frequency_penalty"] = settings.FrequencyPenalty,
            ["repeat_penalty"]    = settings.RepeatPenalty,
            ["messages"] = messages.Select(m =>
            {
                if (m.Role == ChatRole.Tool)
                {
                    return (object)new Dictionary<string, object?>
                    {
                        ["role"] = "tool",
                        ["content"] = m.Content,
                        ["tool_call_id"] = m.ToolCallId
                    };
                }
                
                var msgDict = new Dictionary<string, object?>
                {
                    ["role"] = m.Role.ToString().ToLowerInvariant(),
                    ["content"] = BuildWireMessageContent(m)
                };

                if (m.Role == ChatRole.Assistant && m.ToolCalls?.Any() == true)
                {
                    msgDict["tool_calls"] = m.ToolCalls.Select(t => new Dictionary<string, object?>
                    {
                        ["id"] = t.Id,
                        ["type"] = t.Type,
                        ["function"] = new Dictionary<string, object?>
                        {
                            ["name"] = t.Function.Name,
                            ["arguments"] = t.Function.Arguments
                        }
                    }).ToArray();
                }

                return msgDict;
            }).ToArray()
        };

        // stream_options.include_usage is only meaningful (and valid) for streaming requests.
        // For non-streaming calls usage is returned in the single response body without this flag.
        if (stream)
            payload["stream_options"] = new Dictionary<string, object> { ["include_usage"] = true };

        // Null means "let the server's own default win" — omit the field entirely rather than send
        // a value that overrides a default we never chose.
        if (settings.MaxTokens is { } maxTokens) payload["max_tokens"] = maxTokens;
        if (settings.TopP is { } topP) payload["top_p"] = topP;
        if (settings.MinP is { } minP) payload["min_p"] = minP;

        // The reasoning lever, in this provider's dialect and only for a model that was described as
        // having one. Empty choice = leave the model's own default alone.
        var beforeReasoning = new HashSet<string>(payload.Keys, StringComparer.Ordinal);
        _profile.ShapeReasoning(payload, ReasoningChoice.Parse(settings.ReasoningLevel), settings.ModelReasoning);
        var reasoningFact = DescribeReasoning(payload, beforeReasoning, settings);

        if (tools?.Any() == true)
        {
            payload["tools"] = tools.Select(t =>
            {
                var func = new Dictionary<string, object?>
                {
                    ["name"]        = t.Function.Name,
                    ["description"] = t.Function.Description,
                    ["parameters"]  = ToolSchemaSerializer.Normalize(t.Function.Parameters)
                };
                if (t.Function.StrictSchema)
                    func["strict"] = true;
                return new Dictionary<string, object?> { ["type"] = t.Type, ["function"] = func };
            }).ToArray();
        }

        // The one place a provider dialect gets to differ. Everything above is plain OpenAI-compatible
        // and is identical for LM Studio, vLLM, OpenAI and OpenRouter; the profile adds only what a
        // particular provider needs on top (extra body fields, extra headers).
        _profile.ShapeBody(payload, settings);

        var request = new HttpRequestMessage(HttpMethod.Post, BuildEndpointUri(settings.BaseUrl, "chat/completions"));
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", settings.ApiKey);
        _profile.ShapeHeaders(request.Headers);
        request.Content = JsonContent.Create(payload, null, _jsonOptions);
        return (request, reasoningFact);
    }

    /// <summary>What the reasoning lever became on the wire, as a fact for the turn result: the keys
    /// <see cref="IOpenAiCompatProfile.ShapeReasoning"/> added to the payload, or an explicit "nothing
    /// sent" — which is the answer whenever the model declared no lever, however the level was set.</summary>
    /// <summary>Renders a payload value for the reasoning fact. Written out by hand rather than
    /// serialized: the client's serializer options are the ones that go on the wire, and a diagnostic
    /// string has no business borrowing them.</summary>
    private static string DescribeValue(object? value) => value switch
    {
        null => "null",
        IDictionary<string, object?> map => "{" + string.Join(", ", map.Select(kv => $"{kv.Key}={DescribeValue(kv.Value)}")) + "}",
        bool b => b ? "true" : "false",
        IFormattable f => f.ToString(null, System.Globalization.CultureInfo.InvariantCulture),
        _ => value.ToString() ?? string.Empty
    };

    private ProviderFact DescribeReasoning(IDictionary<string, object> payload, ISet<string> before, LLMSettings settings)
    {
        var added = payload.Keys.Where(k => !before.Contains(k)).OrderBy(k => k, StringComparer.Ordinal).ToList();
        var requested = string.IsNullOrWhiteSpace(settings.ReasoningLevel) ? "(default)" : settings.ReasoningLevel!;
        var sent = added.Count == 0
            ? "(nothing sent)"
            : string.Join(", ", added.Select(k => $"{k}={DescribeValue(payload[k])}"));

        return new ProviderFact
        {
            Key   = "reasoning.wire",
            Label = $"Reasoning (requested {requested})",
            Value = sent,
            Scope = ProviderFactScope.Call
        };
    }

    /// <summary>Builds the OpenAI vision "content parts" array: a text part (if any) followed by one
    /// image_url part per attached data URL. LM Studio routes these to vision-capable models.</summary>
    /// <summary>
    /// Lays a vision message out as parts: each named image is introduced by a text part carrying its
    /// name, and the message's own text comes last.
    /// <para>
    /// Both halves of that are deliberate. The name has nowhere else to go — an <c>image_url</c> part
    /// carries the bytes and nothing else, so an image the sender called <c>seg012.jpg</c> arrives
    /// anonymous unless its name is written out as text right in front of it. And the text goes last
    /// because a picture placed before the question it is about reads better to a vision model than
    /// one placed after (Anthropic's vision guide says so outright, and the same layout is what every
    /// multi-image example in the OpenAI-compatible world uses). Order is preserved throughout: with
    /// no names given, the parts come out exactly as before — the images in sequence, which is then
    /// the only thing identifying them.
    /// </para>
    /// </summary>
    /// <summary>
    /// Formats a message's wire <c>content</c>: attached files are prepended as
    /// <c>&lt;attachment&gt;</c> blocks before <see cref="ChatMessage.Content"/> (either inline text or
    /// lightweight <c>mode="reference"</c> tags), and images produce the multimodal parts array.
    /// </summary>
    internal static object? BuildWireMessageContent(ChatMessage m)
    {
        var effectiveText = m.Content;
        if (m.Files is { Count: > 0 })
        {
            var sb = new StringBuilder();
            foreach (var f in m.Files)
            {
                if (f.Mode == FileAttachmentMode.Inline && f.InlineText != null)
                {
                    sb.Append("<attachment name=\"")
                        .Append(f.Name)
                        .Append("\" uri=\"")
                        .Append(f.Uri)
                        .Append("\" type=\"")
                        .Append(f.ContentType)
                        .Append("\" size=\"")
                        .Append(f.Size)
                        .Append("\">\n")
                        .Append(f.InlineText)
                        .Append("\n</attachment>\n\n");
                }
                else
                {
                    sb.Append("<attachment name=\"")
                        .Append(f.Name)
                        .Append("\" uri=\"")
                        .Append(f.Uri)
                        .Append("\" type=\"")
                        .Append(f.ContentType)
                        .Append("\" size=\"")
                        .Append(f.Size)
                        .Append("\" mode=\"reference\" />\n");
                }
            }
            if (!string.IsNullOrEmpty(m.Content))
                sb.Append(m.Content);
            effectiveText = sb.ToString().TrimEnd('\r', '\n');
        }

        return m.Images is { Count: > 0 }
            ? BuildMultimodalContent(effectiveText, m.Images)
            : (object?)effectiveText;
    }

    internal static object[] BuildMultimodalContent(string? text, List<ImageAttachment> images)
    {
        var parts = new List<object>();
        foreach (var image in images)
        {
            if (image.Label is { Length: > 0 } label)
                parts.Add(new Dictionary<string, object?> { ["type"] = "text", ["text"] = label + ":" });
            parts.Add(new Dictionary<string, object?>
            {
                ["type"] = "image_url",
                ["image_url"] = new Dictionary<string, object?> { ["url"] = image.Url }
            });
        }
        if (!string.IsNullOrEmpty(text))
            parts.Add(new Dictionary<string, object?> { ["type"] = "text", ["text"] = text });
        return parts.ToArray();
    }

    private static Uri BuildEndpointUri(string baseUrl, string relativePath)
    {
        if (!baseUrl.EndsWith('/'))
        {
            baseUrl += "/";
        }

        return new Uri(new Uri(baseUrl), relativePath);
    }

    /// <summary>Sends the request, converting a transport failure (endpoint down, wrong URL, refused
    /// connection) into a typed <see cref="LlmErrorKind.Unreachable"/> error instead of a raw
    /// <see cref="HttpRequestException"/>. A cancelled request is left to propagate as
    /// <see cref="OperationCanceledException"/>.</summary>
    private async Task<HttpResponseMessage> SendWithConnectivityAsync(HttpRequestMessage request, string baseUrl, CancellationToken cancellationToken)
    {
        try
        {
            return await _httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        }
        catch (HttpRequestException ex)
        {
            throw new LlmRequestException(LlmErrorKind.Unreachable,
                $"Could not reach the LLM endpoint at {baseUrl}. Is the server running and the URL correct?",
                ex.StatusCode, ex.ToString());
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            // A timeout (HttpClient.Timeout), not a user cancel.
            throw new LlmRequestException(LlmErrorKind.Unreachable,
                $"The LLM endpoint at {baseUrl} did not respond in time.", null, ex.ToString());
        }
    }

    private async Task EnsureSuccessWithBodyAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode) return;

        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        var failure = ClassifyHttpFailure(response.StatusCode, response.ReasonPhrase, body, _profile);

        // Rate-limit headers are richest on exactly this path — a 429 is the response most likely to
        // carry them, and it never produces a result object. Attaching them to the failure is what
        // stops the most valuable observation from being the one we throw away.
        throw new LlmRequestException(failure.Kind, failure.Message, failure.StatusCode, failure.Detail)
        {
            Signals = RateLimitSignals.From(response.Headers)
        };
    }

    /// <summary>
    /// Normalizes an unsuccessful HTTP response into a typed <see cref="LlmRequestException"/> with a
    /// short, actionable message. Providers disagree on how they report a full context window — OpenAI
    /// and vLLM return a clean 400 whose JSON <c>error.message</c> names the token limits, while LM
    /// Studio commonly returns a 500 with an HTML page — so we key off both the status and the body
    /// text and collapse them into one <see cref="LlmErrorKind.ContextExhausted"/> signal the UI can act on.
    /// Similarly, some providers return 429 when the account balance is exhausted rather than when
    /// rate-limited, and this is distinguished by calling the profile's classifier.
    /// </summary>
    internal static LlmRequestException ClassifyHttpFailure(HttpStatusCode status, string? reason, string? body, IOpenAiCompatProfile profile)
    {
        var providerMessage = ExtractProviderMessage(body);
        var haystack = (providerMessage ?? body ?? string.Empty);

        // OpenAI/vLLM: 400 (or an explicit code) whose message names the context length.
        var looksLikeContext =
            haystack.Contains("context length", StringComparison.OrdinalIgnoreCase) ||
            haystack.Contains("context_length_exceeded", StringComparison.OrdinalIgnoreCase) ||
            haystack.Contains("maximum context", StringComparison.OrdinalIgnoreCase) ||
            haystack.Contains("too many tokens", StringComparison.OrdinalIgnoreCase) ||
            haystack.Contains("reduce the length", StringComparison.OrdinalIgnoreCase);

        if (looksLikeContext)
        {
            var detail = string.IsNullOrWhiteSpace(providerMessage) ? null : providerMessage;
            return new LlmRequestException(LlmErrorKind.ContextExhausted,
                "The conversation is too long for the model's context window. Start a new chat or shorten "
                + "the conversation, then try again."
                + (detail != null ? $" (provider: {Truncate(detail, 200)})" : string.Empty),
                status, body);
        }

        switch ((int)status)
        {
            case 401:
            case 403:
                return new LlmRequestException(LlmErrorKind.AuthFailed,
                    $"The LLM endpoint rejected the request (HTTP {(int)status}). Check the connection's API key.",
                    status, body);
            case 429:
                // Some providers (e.g., OpenRouter) return 429 when the account balance is exhausted, not just when rate-limited.
                // Ask the profile to distinguish: if the provider explicitly signals insufficient balance, classify it as such.
                // This is a provider-specific interpretation; the safe default is RateLimited (waiting may help).
                if (profile.Is429BalanceExhausted(body))
                    return new LlmRequestException(LlmErrorKind.InsufficientCredits,
                        "The account balance is exhausted or the spend limit is reached. Top up the account at the provider's website and try again.",
                        status, body);

                return new LlmRequestException(LlmErrorKind.RateLimited,
                    "The LLM endpoint is rate-limited or overloaded (HTTP 429). Wait a moment and retry.",
                    status, body);
            case 500:
            case 502:
            case 503:
                // LM Studio (llama.cpp) frequently answers a 500 with an HTML page when the prompt
                // overflows the loaded context or the model faults. We cannot be certain which, so the
                // message names the likeliest cause without over-claiming.
                return new LlmRequestException(LlmErrorKind.ProviderError,
                    $"The LLM server returned HTTP {(int)status}. With local runtimes (e.g. LM Studio) this "
                    + "usually means the context window overflowed or the model errored — try a new chat or a "
                    + "smaller request."
                    + (!string.IsNullOrWhiteSpace(providerMessage) ? $" ({Truncate(providerMessage!, 200)})" : string.Empty),
                    status, body);
            default:
                var tail = !string.IsNullOrWhiteSpace(providerMessage) ? providerMessage! : (reason ?? "unknown error");
                return new LlmRequestException(LlmErrorKind.ProviderError,
                    $"The LLM endpoint returned HTTP {(int)status}: {Truncate(tail, 200)}",
                    status, body);
        }
    }

    /// <summary>Pulls a human message out of an OpenAI/vLLM-style error body (<c>{"error":{"message":…}}</c>
    /// or <c>{"message":…}</c>). Returns null for HTML/empty/unparseable bodies.</summary>
    internal static string? ExtractProviderMessage(string? body)
    {
        if (string.IsNullOrWhiteSpace(body)) return null;
        var trimmed = body.TrimStart();
        if (!trimmed.StartsWith('{')) return null; // HTML error page etc.
        try
        {
            using var doc = JsonDocument.Parse(body);
            var root = doc.RootElement;
            if (root.TryGetProperty("error", out var err))
            {
                if (err.ValueKind == JsonValueKind.String) return err.GetString();
                if (err.ValueKind == JsonValueKind.Object && err.TryGetProperty("message", out var em))
                    return em.GetString();
            }
            if (root.TryGetProperty("message", out var m) && m.ValueKind == JsonValueKind.String)
                return m.GetString();
        }
        catch (JsonException) { /* not JSON we understand */ }
        return null;
    }

    private static string Truncate(string s, int max)
        => s.Length <= max ? s : s[..max] + "…";

    // ─── Accumulator helper ───────────────────────────────────────────────────

    private sealed class ToolCallAccumulator
    {
        public string Id        { get; set; } = string.Empty;
        public string Type      { get; set; } = "function";
        public string Name      { get; set; } = string.Empty;
        public StringBuilder Arguments { get; } = new();
    }
}
