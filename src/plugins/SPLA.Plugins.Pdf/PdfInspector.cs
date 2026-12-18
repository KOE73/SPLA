using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;

namespace SPLA.Plugins.Pdf;

internal sealed record PdfPageDiagnostic(
    int PageNumber,
    double WidthPt,
    double HeightPt,
    int RotationDeg,
    int NonWhitespaceChars,
    int ImageCount,
    string Kind);

internal sealed record PdfDocumentDiagnostic(
    string Version,
    int PageCount,
    bool IsEncrypted,
    string? Title,
    string? Author,
    string? Subject,
    string? Creator,
    string? Producer,
    string? Created,
    string? Modified,
    IReadOnlyList<PdfPageDiagnostic> Pages);

/// <summary>
/// Inspects a PDF container using pure-.NET PdfPig: document metadata, page count, rotation,
/// text character density, and embedded image count per page.
/// </summary>
internal static class PdfInspector
{
    private const int TextLayerCharThreshold = 30;

    public static PdfDocumentDiagnostic Inspect(byte[] bytes, CancellationToken ct = default)
    {
        using var document = PdfDocument.Open(bytes);

        string? title = null, author = null, subject = null, creator = null, producer = null, created = null, modified = null;
        try
        {
            var info = document.Information;
            title = CleanMeta(info?.Title);
            author = CleanMeta(info?.Author);
            subject = CleanMeta(info?.Subject);
            creator = CleanMeta(info?.Creator);
            producer = CleanMeta(info?.Producer);
            created = CleanMeta(info?.CreationDate);
            modified = CleanMeta(info?.ModifiedDate);
        }
        catch
        {
            // Malformed Info dictionaries in real-world scans must not block inspection.
        }

        var pages = new List<PdfPageDiagnostic>(document.NumberOfPages);
        for (var i = 1; i <= document.NumberOfPages; i++)
        {
            ct.ThrowIfCancellationRequested();
            var page = document.GetPage(i);
            var text = ExtractPageTextSafe(page);
            var nonWs = CountNonWhitespace(text);
            var images = CountImagesSafe(page);

            var kind = (nonWs >= TextLayerCharThreshold, images > 0) switch
            {
                (true, false) => "text",
                (false, true) => "scan",
                (true, true) => "mixed",
                (false, false) => "empty"
            };

            pages.Add(new PdfPageDiagnostic(
                PageNumber: i,
                WidthPt: Math.Round(page.Width, 1),
                HeightPt: Math.Round(page.Height, 1),
                RotationDeg: page.Rotation.Value,
                NonWhitespaceChars: nonWs,
                ImageCount: images,
                Kind: kind));
        }

        return new PdfDocumentDiagnostic(
            Version: document.Version.ToString(System.Globalization.CultureInfo.InvariantCulture),
            PageCount: document.NumberOfPages,
            IsEncrypted: document.IsEncrypted,
            Title: title,
            Author: author,
            Subject: subject,
            Creator: creator,
            Producer: producer,
            Created: created,
            Modified: modified,
            Pages: pages);
    }

    internal static string ExtractPageTextSafe(Page page)
    {
        try
        {
            var ordered = ContentOrderTextExtractor.GetText(page);
            if (!string.IsNullOrWhiteSpace(ordered)) return ordered;
        }
        catch
        {
            // Fall through to raw page text.
        }

        try
        {
            return page.Text ?? string.Empty;
        }
        catch
        {
            return string.Empty;
        }
    }

    internal static int CountImagesSafe(Page page)
    {
        try
        {
            return page.NumberOfImages;
        }
        catch
        {
            try
            {
                return page.GetImages().Count();
            }
            catch
            {
                return 0;
            }
        }
    }

    private static int CountNonWhitespace(string text)
    {
        var count = 0;
        foreach (var ch in text)
        {
            if (!char.IsWhiteSpace(ch)) count++;
        }

        return count;
    }

    private static string? CleanMeta(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
