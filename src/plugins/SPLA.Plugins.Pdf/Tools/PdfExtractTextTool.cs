using System.Text.Json;
using SPLA.Documents;
using SPLA.Documents.Rendering;
using SPLA.Domain.Agent;
using SPLA.Domain.Models;
using SPLA.Domain.Resources;
using SPLA.MCP.Core.Interfaces;
using SPLA.MCP.Core.Json;
using SPLA.MCP.Core.Tools;
using UglyToad.PdfPig;

namespace SPLA.Plugins.Pdf.Tools;

/// <summary>
/// <c>pdf_extract_text</c> — extracts the digital text layer from selected pages of a PDF
/// into Markdown, plain text, or a typed JSON block tree, marking pages without text explicitly.
/// </summary>
public sealed class PdfExtractTextTool(ResourceRegistry? resources = null) : IMcpTool
{
    private const int MaxPagesPerCall = 200;
    private readonly PdfTextExtractor _extractor = new();

    public string Name => "pdf_extract_text";

    public ToolDefinition GetDefinition() => new()
    {
        Type = "function",
        Function = new ToolFunctionDefinition
        {
            Name = Name,
            Description =
                "Extracts the embedded text layer from selected PDF pages as markdown, text, or json. " +
                "Scanned pages without a text layer are marked explicitly.",
            Details = DetailsText,
            Scope = ToolScope.Project,
            Effect = ToolEffect.Read,
            Risk = ToolRisk.Low,
            StrictSchema = true,
            Parameters = new
            {
                type = "object",
                properties = new
                {
                    path = new
                    {
                        type = "string",
                        description = "Workspace path, attachment:// URI (e.g. attachment://chat/doc.pdf), or a blob:<handle>."
                    },
                    pages = new
                    {
                        type = new[] { "string", "null" },
                        description = "1-based page selection such as '1', '1-5', or '1,3,5-7'. Null or 'all' reads all pages (up to 200 pages per call)."
                    },
                    @as = new
                    {
                        type = new[] { "string", "null" },
                        @enum = new[] { "markdown", "text", "json" },
                        description = "Output format: 'markdown' (default), 'text', or 'json'."
                    },
                    output = SchemaParts.Output,
                    output_name = SchemaParts.OutputName
                },
                required = new[] { "path", "pages", "as", "output", "output_name" }
            }
        }
    };

    private const string DetailsText = """
        tool: pdf_extract_text

        summary: Extract digital text layer from PDF pages.

        arguments:
          path:  workspace path to a .pdf, an attachment:// URI, or a blob:<handle>.
          pages: '1', '2-5', '1,3,5-7', or 'all' (default: all pages, capped at 200 per call).
          as:
            markdown: default. Page section breaks and paragraphs.
            text:     plain text without markup.
            json:     {metadata, blocks[]} with typed nodes.

        notes:
          - Pages without an embedded text layer (image scans) emit an explicit marker rather than blank output.
          - Large PDFs: set output='blob' or select a narrower page range.

        examples:
          - request: { path: "attachment://chat/contract.pdf", pages: "1-3", as: "markdown", output: null, output_name: null }
        """;

    public async Task<ToolResult> ExecuteAsync(string argumentsJson, CancellationToken cancellationToken = default)
    {
        try
        {
            using var document = JsonDocument.Parse(string.IsNullOrWhiteSpace(argumentsJson) ? "{}" : argumentsJson);
            var root = document.RootElement;

            var path = ToolJson.GetStringTrimmed(root, "path");
            var (ok, bytes, name, _, error) = await PdfToolPaths.TryReadAsync(path, resources, cancellationToken).ConfigureAwait(false);
            if (!ok) return ToolResult.Fail($"Error: {error}", "path not readable");

            int totalPages;
            try
            {
                using var pdf = PdfDocument.Open(bytes);
                totalPages = pdf.NumberOfPages;
            }
            catch (OperationCanceledException) { throw; }
            catch (Exception ex)
            {
                return ToolResult.Fail($"Error: '{name}' could not be read as a PDF document — {ex.Message}", "not a pdf");
            }

            var pagesSpec = PdfToolPaths.CleanOptionalString(root, "pages");
            if (!PdfPageRange.TryParse(pagesSpec, totalPages, defaultSinglePage: null, MaxPagesPerCall, out var selectedPages, out var rangeError))
                return ToolResult.Fail($"Error: {rangeError}", "invalid page range");

            var renderer = RendererFor(PdfToolPaths.CleanOptionalString(root, "as"));
            var extracted = _extractor.Extract(bytes, name, selectedPages, cancellationToken);
            var rendered = renderer.Render(extracted);

            var target = DataChannel.ParseTarget(PdfToolPaths.CleanOptionalString(root, "output"));
            if (target == OutputTarget.Context)
                return ToolResult.Text(rendered);

            var summary = $"pdf_extract_text: {name} — {selectedPages.Count} page(s), {rendered.Length} chars";
            return ToolResult.Text(DataChannel.Route(
                target,
                BlobPayload.OfText(rendered, renderer.TargetType),
                summary,
                PdfToolPaths.CleanOptionalString(root, "output_name")));
        }
        catch (JsonException) { return ToolResult.Fail("Error: Invalid JSON arguments.", "invalid json"); }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch (Exception ex) { return ToolResult.Fail($"Error: {ex.Message}", ex.GetType().Name); }
    }

    private static IContextRenderer RendererFor(string? requested) => requested?.ToLowerInvariant() switch
    {
        "json" => new JsonContextRenderer(),
        "text" or "plain" or "txt" => new PlainTextContextRenderer(),
        _ => new MarkdownContextRenderer()
    };
}
