using System.Globalization;
using System.Text;
using System.Text.Json;
using SPLA.Domain.Agent;
using SPLA.Domain.Models;
using SPLA.Domain.Resources;
using SPLA.MCP.Core.Interfaces;
using SPLA.MCP.Core.Json;
using SPLA.MCP.Core.Tools;
using UglyToad.PdfPig;

namespace SPLA.Plugins.Pdf.Tools;

/// <summary>
/// <c>pdf_render_pages</c> — renders selected PDF pages to PNG images at bounded resolution,
/// stores them in the chat's blob store, and attaches <see cref="ToolImage"/> frames for visual inspection.
/// </summary>
public sealed class PdfRenderPagesTool(ResourceRegistry? resources = null) : IMcpTool
{
    private const int MaxRenderedPagesPerCall = 8;

    public string Name => "pdf_render_pages";

    public ToolDefinition GetDefinition() => new()
    {
        Type = "function",
        Function = new ToolFunctionDefinition
        {
            Name = Name,
            Description =
                "Renders selected PDF pages as full-page PNG images (compositing scans, masks, rotations, " +
                "and vector stamps), stores each page as a blob:<handle>, and shows the images for visual reading.",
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
                    },
                    pages = new
                    {
                        type = new[] { "string", "null" },
                        description = "1-based page selection to render, e.g. '1', '1-2', or '1,3' (at most 8 pages per call). Null renders page 1."
                    },
                    max_side = new
                    {
                        type = new[] { "integer", "null" },
                        description = "Maximum pixel size of the rendered page's longer side (256..3072). Null or 0 uses 1568 px."
                    },
                    keep = SchemaParts.ImageKeepParameter
                },
                required = new[] { "path", "pages", "max_side", "keep" }
            }
        }
    };

    private const string DetailsText = """
        tool: pdf_render_pages

        summary: Render PDF pages to PNG and attach them for visual reading.

        arguments:
          path:     workspace path to a .pdf, an attachment:// URI, or a blob:<handle>.
          pages:    1-based selection ('1', '1-2', '1,3'), at most 8 pages per call. Null renders page 1.
          max_side: longest-side pixel bound (256..3072). Null or 0 uses 1568 px.
          keep:     'once' (working frame), 'pinned' (kept for whole chat), or null (chat default).

        examples:
          - request: { path: "attachment://chat/scan.pdf", pages: "1", max_side: 0, keep: null }
          - request: { path: "scans/invoice.pdf", pages: "1-2", max_side: 1568, keep: "once" }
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
            if (!PdfPageRange.TryParse(pagesSpec, totalPages, defaultSinglePage: 1, MaxRenderedPagesPerCall, out var selectedPages, out var rangeError))
                return ToolResult.Fail($"Error: {rangeError}", "invalid page range");

            var rawMax = ToolJson.GetInt32(root, "max_side", 0);
            var maxSide = rawMax <= 0
                ? PdfPageRenderer.DefaultMaxSidePx
                : Math.Clamp(rawMax, PdfPageRenderer.MinMaxSidePx, PdfPageRenderer.MaxMaxSidePx);

            var keep = SchemaParts.ParseImageKeep(PdfToolPaths.CleanOptionalString(root, "keep"));
            var session = AgentSessionScope.Current;
            var stem = SafeStem(name);

            var report = new StringBuilder();
            report.Append("Rendered ").Append(selectedPages.Count.ToString(CultureInfo.InvariantCulture))
                .Append(" page(s) from ").Append(name)
                .Append(" (total ").Append(totalPages.ToString(CultureInfo.InvariantCulture)).Append(" page(s), max_side=")
                .Append(maxSide.ToString(CultureInfo.InvariantCulture)).Append(" px):\n");

            var contents = new List<ToolContent>(1 + selectedPages.Count);
            var images = new List<ToolImage>(selectedPages.Count);

            foreach (var pageNumber in selectedPages)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var rendered = PdfPageRenderer.RenderPagePng(bytes, pageNumber, maxSide);
                var handle = session?.Blobs.Put(
                    BlobPayload.OfBytes(rendered.PngBytes, "image/png"),
                    name: $"{stem}-p{pageNumber}");

                report.Append("  page ").Append(pageNumber.ToString(CultureInfo.InvariantCulture))
                    .Append(": ").Append(rendered.WidthPx.ToString(CultureInfo.InvariantCulture))
                    .Append('x').Append(rendered.HeightPx.ToString(CultureInfo.InvariantCulture)).Append(" px")
                    .Append(", ").Append(rendered.PngBytes.Length.ToString(CultureInfo.InvariantCulture)).Append(" bytes");
                if (handle is not null)
                    report.Append(", ").Append(handle);
                report.Append('\n');

                var label = handle ?? $"{name}#page={pageNumber}";
                images.Add(new ToolImage(
                    Convert.ToBase64String(rendered.PngBytes),
                    "image/png",
                    keep,
                    label));
            }

            contents.Add(new ToolText(report.ToString().TrimEnd()));
            contents.AddRange(images);
            return ToolResult.From(contents.ToArray());
        }
        catch (JsonException) { return ToolResult.Fail("Error: Invalid JSON arguments.", "invalid json"); }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch (Exception ex) { return ToolResult.Fail($"Error: {ex.Message}", ex.GetType().Name); }
    }

    private static string SafeStem(string name)
    {
        var raw = Path.GetFileNameWithoutExtension(name);
        if (string.IsNullOrWhiteSpace(raw)) return "pdf";
        var cleaned = new string(raw.Select(c => char.IsLetterOrDigit(c) || c is '-' or '_' ? c : '-').ToArray()).Trim('-');
        return string.IsNullOrWhiteSpace(cleaned) ? "pdf" : cleaned;
    }
}
