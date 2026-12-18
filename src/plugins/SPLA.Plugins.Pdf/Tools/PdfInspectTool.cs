using System.Globalization;
using System.Text;
using System.Text.Json;
using SPLA.Domain.Models;
using SPLA.Domain.Resources;
using SPLA.MCP.Core.Interfaces;
using SPLA.MCP.Core.Json;

namespace SPLA.Plugins.Pdf.Tools;

/// <summary>
/// <c>pdf_inspect</c> — deterministic metadata and per-page diagnostics for a PDF file
/// (page count, dimensions, rotation, text character count, embedded image count, and page kind).
/// </summary>
public sealed class PdfInspectTool(ResourceRegistry? resources = null) : IMcpTool
{
    private const int MaxListedPages = 100;

    public string Name => "pdf_inspect";

    public ToolDefinition GetDefinition() => new()
    {
        Type = "function",
        Function = new ToolFunctionDefinition
        {
            Name = Name,
            Description =
                "Inspects a PDF file and returns page count, document metadata, and per-page diagnostics " +
                "(dimensions, rotation, text character count, embedded image count, and page kind: text, scan, mixed, or empty).",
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
                        description = "Workspace path, attachment:// URI (e.g. attachment://chat/scan.pdf), or a blob:<handle>."
                    }
                },
                required = new[] { "path" }
            }
        }
    };

    private const string DetailsText = """
        tool: pdf_inspect

        summary: PDF metadata and per-page classification (text / scan / mixed / empty).

        arguments:
          path: workspace path to a .pdf, an attachment:// URI, or a blob:<handle>.

        output:
          Header with file name, byte size, PDF version, page count, summary counts, and present metadata.
          Per-page lines (up to 100 pages) with kind, size in pt, /Rotate angle, text chars, and image count.

        examples:
          - request: { path: "attachment://chat/scan.pdf" }
          - request: { path: "docs/contract.pdf" }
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

            PdfDocumentDiagnostic info;
            try
            {
                info = PdfInspector.Inspect(bytes, cancellationToken);
            }
            catch (OperationCanceledException) { throw; }
            catch (Exception ex)
            {
                return ToolResult.Fail($"Error: '{name}' could not be read as a PDF document — {ex.Message}", "not a pdf");
            }

            var sb = new StringBuilder();
            sb.Append("file: ").Append(name).Append('\n');
            sb.Append("size_bytes: ").Append(bytes.Length.ToString(CultureInfo.InvariantCulture)).Append('\n');
            sb.Append("pdf_version: ").Append(info.Version).Append('\n');
            sb.Append("pages: ").Append(info.PageCount.ToString(CultureInfo.InvariantCulture)).Append('\n');
            if (info.IsEncrypted) sb.Append("encrypted: true\n");

            var scanCount = info.Pages.Count(p => p.Kind == "scan");
            var textCount = info.Pages.Count(p => p.Kind == "text");
            var mixedCount = info.Pages.Count(p => p.Kind == "mixed");
            var emptyCount = info.Pages.Count(p => p.Kind == "empty");
            sb.Append("summary: ")
                .Append(scanCount).Append(" scan, ")
                .Append(textCount).Append(" text, ")
                .Append(mixedCount).Append(" mixed, ")
                .Append(emptyCount).Append(" empty\n");

            AppendMeta(sb, "title", info.Title);
            AppendMeta(sb, "author", info.Author);
            AppendMeta(sb, "subject", info.Subject);
            AppendMeta(sb, "creator", info.Creator);
            AppendMeta(sb, "producer", info.Producer);
            AppendMeta(sb, "created", info.Created);
            AppendMeta(sb, "modified", info.Modified);

            sb.Append("page_details:\n");
            var limit = Math.Min(info.Pages.Count, MaxListedPages);
            for (var i = 0; i < limit; i++)
            {
                var p = info.Pages[i];
                sb.Append("  page ").Append(p.PageNumber.ToString(CultureInfo.InvariantCulture))
                    .Append(": ").Append(p.Kind)
                    .Append(" | ").Append(p.WidthPt.ToString("0.#", CultureInfo.InvariantCulture))
                    .Append('x').Append(p.HeightPt.ToString("0.#", CultureInfo.InvariantCulture)).Append(" pt")
                    .Append(" | rot=").Append(p.RotationDeg.ToString(CultureInfo.InvariantCulture))
                    .Append(" | chars=").Append(p.NonWhitespaceChars.ToString(CultureInfo.InvariantCulture))
                    .Append(" | images=").Append(p.ImageCount.ToString(CultureInfo.InvariantCulture))
                    .Append('\n');
            }

            if (info.Pages.Count > MaxListedPages)
            {
                sb.Append("  ... (").Append((info.Pages.Count - MaxListedPages).ToString(CultureInfo.InvariantCulture))
                    .Append(" more page(s) omitted)\n");
            }

            return ToolResult.Text(sb.ToString().TrimEnd());
        }
        catch (JsonException) { return ToolResult.Fail("Error: Invalid JSON arguments.", "invalid json"); }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch (Exception ex) { return ToolResult.Fail($"Error: {ex.Message}", ex.GetType().Name); }
    }

    private static void AppendMeta(StringBuilder sb, string label, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
            sb.Append(label).Append(": ").Append(value).Append('\n');
    }
}
