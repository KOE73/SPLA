using System.Text;
using SPLA.Documents;
using SPLA.Documents.Rendering;
using SPLA.Domain.Formats;
using SPLA.Domain.Resources;

namespace SPLA.Plugins.Pdf.Formats;

/// <summary>
/// Projects <c>application/pdf</c> onto textual formats (<c>text/markdown</c>, <c>text/plain</c>,
/// <c>application/json</c>) through <see cref="PdfTextExtractor"/>.
/// </summary>
internal sealed class PdfTextRenderConverter(
    PdfTextExtractor extractor,
    IContextRenderer renderer,
    string summary) : IFormatConverter
{
    public string SourceType => DocumentContentTypes.Pdf;

    public string TargetType => renderer.TargetType;

    public string Summary => summary;

    public async Task<ResourceContent> ConvertAsync(
        ResourceContent source,
        IReadOnlyDictionary<string, object?>? options,
        CancellationToken ct = default)
    {
        using var stream = new MemoryStream(source.Bytes ?? []);
        var document = await extractor.ExtractAsync(stream, "document.pdf", ct).ConfigureAwait(false);
        var rendered = renderer.Render(document);

        return new ResourceContent(Encoding.UTF8.GetBytes(rendered), renderer.TargetType);
    }
}

/// <summary>
/// Projects <c>application/pdf</c> onto <c>image/png</c> by rasterizing page 1 at default resolution,
/// enabling <c>resource_read … as: image/png</c> and <c>image_view</c> on PDF blobs.
/// </summary>
internal sealed class PdfFirstPagePngConverter : IFormatConverter
{
    public string SourceType => DocumentContentTypes.Pdf;

    public string TargetType => "image/png";

    public string Summary => "PDF page 1 rasterized to PNG — viewable picture composited with text, images, scans, stamps, and annotations";

    public Task<ResourceContent> ConvertAsync(
        ResourceContent source,
        IReadOnlyDictionary<string, object?>? options,
        CancellationToken ct = default)
    {
        var bytes = source.Bytes ?? [];
        if (bytes.Length == 0)
            throw new InvalidOperationException("PDF payload is empty.");

        var rendered = PdfPageRenderer.RenderPagePng(bytes, pageNumber: 1, PdfPageRenderer.DefaultMaxSidePx);
        return Task.FromResult(new ResourceContent(rendered.PngBytes, "image/png"));
    }
}
