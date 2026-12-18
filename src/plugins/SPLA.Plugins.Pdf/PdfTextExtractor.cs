using System.Globalization;
using System.Text.RegularExpressions;
using SPLA.Documents;
using UglyToad.PdfPig;

namespace SPLA.Plugins.Pdf;

/// <summary>
/// Extracts a PDF's digital text layer into a <see cref="ContextDocument"/> block tree,
/// preserving page boundaries and marking pages that have no extractable text layer.
/// </summary>
internal sealed partial class PdfTextExtractor : IDocumentExtractor
{
    public IReadOnlyCollection<string> SourceTypes => [DocumentContentTypes.Pdf];

    public Task<ContextDocument> ExtractAsync(
        Stream source, string sourceName, CancellationToken ct = default)
        => ExtractAsync(source, sourceName, selectedPages: null, ct);

    public async Task<ContextDocument> ExtractAsync(
        Stream source,
        string sourceName,
        IReadOnlyList<int>? selectedPages,
        CancellationToken ct = default)
    {
        using var ms = new MemoryStream();
        await source.CopyToAsync(ms, ct).ConfigureAwait(false);
        return Extract(ms.ToArray(), sourceName, selectedPages, ct);
    }

    public ContextDocument Extract(
        byte[] bytes,
        string sourceName,
        IReadOnlyList<int>? selectedPages = null,
        CancellationToken ct = default)
    {
        using var document = PdfDocument.Open(bytes);

        string? title = null, author = null, created = null, modified = null;
        try
        {
            var info = document.Information;
            title = CleanMeta(info?.Title);
            author = CleanMeta(info?.Author);
            created = CleanMeta(info?.CreationDate);
            modified = CleanMeta(info?.ModifiedDate);
        }
        catch
        {
            // Ignore malformed metadata dictionaries.
        }

        var pageNumbers = selectedPages ?? AllPages(document.NumberOfPages);
        var extra = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["pages"] = document.NumberOfPages.ToString(CultureInfo.InvariantCulture)
        };

        var blocks = new List<ContextBlock>();
        var showPageMarkers = document.NumberOfPages > 1 || selectedPages is not null;

        foreach (var pageNum in pageNumbers)
        {
            ct.ThrowIfCancellationRequested();
            if (pageNum < 1 || pageNum > document.NumberOfPages)
                throw new ArgumentOutOfRangeException(
                    nameof(selectedPages),
                    $"Page {pageNum} is out of range (document has {document.NumberOfPages} page(s)).");

            if (showPageMarkers)
                blocks.Add(new SectionBreak($"Page {pageNum}"));

            var page = document.GetPage(pageNum);
            var rawText = PdfInspector.ExtractPageTextSafe(page);
            if (string.IsNullOrWhiteSpace(rawText))
            {
                var imageCount = PdfInspector.CountImagesSafe(page);
                blocks.Add(new ParagraphBlock(imageCount > 0
                    ? $"[Page {pageNum}: no text layer ({imageCount} embedded image(s) / scan) — use pdf_render_pages to view this page]"
                    : $"[Page {pageNum}: no text layer]"));
                continue;
            }

            var paragraphs = BlankLineSplitRegex().Split(rawText.Replace("\r\n", "\n", StringComparison.Ordinal));
            var addedAny = false;
            foreach (var rawParagraph in paragraphs)
            {
                var trimmed = rawParagraph.Trim();
                if (trimmed.Length == 0) continue;
                blocks.Add(new ParagraphBlock(trimmed));
                addedAny = true;
            }

            if (!addedAny)
                blocks.Add(new ParagraphBlock($"[Page {pageNum}: no text layer]"));
        }

        var metadata = new DocumentMetadata(
            SourceName: sourceName,
            SourceType: DocumentContentTypes.Pdf,
            Title: title,
            Author: author,
            Created: created,
            Modified: modified,
            Extra: extra);

        return new ContextDocument(metadata, blocks);
    }

    private static IReadOnlyList<int> AllPages(int count)
    {
        var pages = new int[count];
        for (var i = 0; i < count; i++) pages[i] = i + 1;
        return pages;
    }

    private static string? CleanMeta(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    [GeneratedRegex(@"\n\s*\n", RegexOptions.CultureInvariant)]
    private static partial Regex BlankLineSplitRegex();
}
