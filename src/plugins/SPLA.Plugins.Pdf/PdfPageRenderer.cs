using PDFtoImage;
using SkiaSharp;

namespace SPLA.Plugins.Pdf;

internal sealed record RenderedPdfPage(int PageNumber, byte[] PngBytes, int WidthPx, int HeightPx);

/// <summary>
/// Full-page PDF rasterizer backed by PDFium + SkiaSharp (<c>PDFtoImage</c>).
/// Unlike extracting embedded image XObjects, full-page compositing handles tiled scan strips,
/// MRC masks, CCITT/JBIG2/JPX/CMYK filters, <c>/Rotate</c> transforms, vector strokes, stamps,
/// and PDF annotations identically to a desktop reader.
/// </summary>
internal static class PdfPageRenderer
{
    public const int DefaultMaxSidePx = 1568;
    public const int MinMaxSidePx = 256;
    public const int MaxMaxSidePx = 3072;

    // PDFium builds with thread-unsafe global state on some operations; serialize native render calls.
    private static readonly object PdfiumLock = new();

    public static RenderedPdfPage RenderPagePng(byte[] pdfBytes, int pageNumber, int maxSidePx = DefaultMaxSidePx)
    {
        if (!(OperatingSystem.IsWindows() || OperatingSystem.IsLinux() || OperatingSystem.IsMacOS()))
            throw new PlatformNotSupportedException("PDF page rendering requires Windows, Linux, or macOS.");

        var targetMaxSide = maxSidePx <= 0 ? DefaultMaxSidePx : Math.Clamp(maxSidePx, MinMaxSidePx, MaxMaxSidePx);

        lock (PdfiumLock)
        {
#pragma warning disable CA1416 // Guarded for Windows, Linux, and macOS above; Android 31+ is not targeted by SPLA.
            var pageIndex = Index.FromStart(pageNumber - 1);
            var sizePt = Conversion.GetPageSize(pdfBytes, page: pageIndex);
            var longestPt = Math.Max(sizePt.Width, sizePt.Height);
            if (longestPt <= 0) longestPt = 792f;

            var dpi = (int)Math.Clamp(Math.Round(targetMaxSide * 72.0 / longestPt), 36, 600);
            var options = new RenderOptions
            {
                Dpi = dpi,
                WithAnnotations = true,
                WithFormFill = true,
                WithAspectRatio = true,
                BackgroundColor = SKColors.White,
                Width = sizePt.Width >= sizePt.Height ? targetMaxSide : null,
                Height = sizePt.Width < sizePt.Height ? targetMaxSide : null
            };

            using var bitmap = Conversion.ToImage(pdfBytes, page: pageIndex, options: options);
#pragma warning restore CA1416
            using var finalBitmap = EnsureBoundedAndOpaque(bitmap, targetMaxSide);
            using var image = SKImage.FromBitmap(finalBitmap);
            using var data = image.Encode(SKEncodedImageFormat.Png, 100);

            return new RenderedPdfPage(pageNumber, data.ToArray(), finalBitmap.Width, finalBitmap.Height);
        }
    }

    private static SKBitmap EnsureBoundedAndOpaque(SKBitmap source, int maxSidePx)
    {
        var width = source.Width;
        var height = source.Height;
        var longest = Math.Max(width, height);

        var targetWidth = width;
        var targetHeight = height;
        if (longest > maxSidePx && longest > 0)
        {
            var scale = (double)maxSidePx / longest;
            targetWidth = Math.Max(1, (int)Math.Round(width * scale));
            targetHeight = Math.Max(1, (int)Math.Round(height * scale));
        }

        var output = new SKBitmap(new SKImageInfo(targetWidth, targetHeight, SKColorType.Bgra8888, SKAlphaType.Opaque));
        using (var canvas = new SKCanvas(output))
        {
            canvas.Clear(SKColors.White);
            using var paint = new SKPaint { FilterQuality = SKFilterQuality.High };
            canvas.DrawBitmap(source, new SKRect(0, 0, targetWidth, targetHeight), paint);
        }

        return output;
    }
}
