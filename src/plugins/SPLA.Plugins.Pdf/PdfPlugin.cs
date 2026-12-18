using SPLA.Documents;
using SPLA.Documents.Rendering;
using SPLA.Domain.Formats;
using SPLA.Domain.Resources;
using SPLA.Domain.Settings;
using SPLA.MCP.Core.Interfaces;
using SPLA.Plugins.Pdf.Formats;
using SPLA.Plugins.Pdf.Tools;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Fonts.Standard14Fonts;
using UglyToad.PdfPig.Writer;

namespace SPLA.Plugins.Pdf;

/// <summary>
/// PDF capability plugin: pure-.NET inspection and text-layer extraction via PdfPig, plus
/// full-page rasterization via PDFium + SkiaSharp (<c>PDFtoImage</c>) so both digital PDFs and
/// complex scans/rotated/stamped pages can be read deterministically.
/// </summary>
public sealed class PdfPlugin : ISplaPlugin, ISplaPluginSelfCheck
{
    public IEnumerable<IMcpTool> Initialize(ResolvedSettings settings)
    {
        var resources = ResourceRegistry.For(settings);
        RegisterConversions(settings);

        return
        [
            new PdfInspectTool(resources),
            new PdfExtractTextTool(resources),
            new PdfRenderPagesTool(resources)
        ];
    }

    public PluginHealth CheckHealth()
    {
        try
        {
            var builder = new PdfDocumentBuilder();
            var font = builder.AddStandard14Font(Standard14Font.Helvetica);
            var page = builder.AddPage(PageSize.A4);
            page.AddText("SPLA PDF self-check", 12, new UglyToad.PdfPig.Core.PdfPoint(40, 780), font);
            var pdfBytes = builder.Build();

            var info = PdfInspector.Inspect(pdfBytes);
            if (info.PageCount != 1)
                return PluginHealth.Degraded($"Unexpected self-check page count: {info.PageCount}.");

            var rendered = PdfPageRenderer.RenderPagePng(pdfBytes, pageNumber: 1, maxSidePx: 256);
            if (rendered.PngBytes.Length < 8 ||
                rendered.PngBytes[0] != 0x89 ||
                rendered.PngBytes[1] != 0x50 ||
                rendered.PngBytes[2] != 0x4E ||
                rendered.PngBytes[3] != 0x47)
            {
                return PluginHealth.Degraded("PDF page renderer did not produce a valid PNG payload.");
            }

            return PluginHealth.Ok;
        }
        catch (Exception ex)
        {
            return PluginHealth.Degraded($"PDF backend unavailable: {ex.Message}");
        }
    }

    private static void RegisterConversions(ResolvedSettings settings)
    {
        var registry = FormatConverterRegistry.For(settings);
        var extractor = new PdfTextExtractor();

        registry.Register(new PdfTextRenderConverter(
            extractor,
            new MarkdownContextRenderer(),
            "PDF text layer to Markdown — page markers and paragraphs; scanned pages are flagged explicitly"));

        registry.Register(new PdfTextRenderConverter(
            extractor,
            new PlainTextContextRenderer(),
            "PDF text layer to plain text — extracted text per page with no markup"));

        registry.Register(new PdfTextRenderConverter(
            extractor,
            new JsonContextRenderer(),
            "PDF text layer to a JSON block tree — metadata and typed page/paragraph blocks"));

        registry.Register(new PdfFirstPagePngConverter());
    }
}
