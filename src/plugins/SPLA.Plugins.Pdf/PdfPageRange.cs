using System.Globalization;

namespace SPLA.Plugins.Pdf;

/// <summary>
/// Deterministic 1-based page specification parser (<c>"1"</c>, <c>"2-5"</c>, <c>"1,3,5-7"</c>, <c>"all"</c>).
/// </summary>
internal static class PdfPageRange
{
    public static bool TryParse(
        string? spec,
        int pageCount,
        int? defaultSinglePage,
        int maxSelectedPages,
        out IReadOnlyList<int> pages,
        out string? error)
    {
        pages = [];
        error = null;

        if (pageCount <= 0)
        {
            error = "PDF document has no pages.";
            return false;
        }

        var normalized = spec?.Trim();
        if (string.IsNullOrWhiteSpace(normalized) || normalized.Equals("null", StringComparison.OrdinalIgnoreCase))
        {
            if (defaultSinglePage.HasValue)
            {
                var single = defaultSinglePage.Value;
                if (single < 1 || single > pageCount)
                {
                    error = $"Page {single} is out of range (document has {pageCount} page(s)).";
                    return false;
                }

                pages = [single];
                return true;
            }

            return SelectAll(pageCount, maxSelectedPages, out pages, out error);
        }

        if (normalized.Equals("all", StringComparison.OrdinalIgnoreCase))
            return SelectAll(pageCount, maxSelectedPages, out pages, out error);

        var selected = new List<int>();
        var seen = new HashSet<int>();
        var parts = normalized.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length == 0)
        {
            error = $"Invalid page selection '{spec}'. Use 1-based numbers or ranges like '1', '1-3', '1,3,5-7'.";
            return false;
        }

        foreach (var part in parts)
        {
            var dash = part.IndexOf('-', StringComparison.Ordinal);
            if (dash < 0)
            {
                if (!int.TryParse(part, NumberStyles.Integer, CultureInfo.InvariantCulture, out var page))
                {
                    error = $"Invalid page token '{part}'. Expected a 1-based page number or range.";
                    return false;
                }

                if (!TryAddPage(page, pageCount, maxSelectedPages, selected, seen, out error))
                    return false;

                continue;
            }

            var left = part[..dash].Trim();
            var right = part[(dash + 1)..].Trim();
            if (!int.TryParse(left, NumberStyles.Integer, CultureInfo.InvariantCulture, out var start)
                || !int.TryParse(right, NumberStyles.Integer, CultureInfo.InvariantCulture, out var end))
            {
                error = $"Invalid page range '{part}'. Expected 'start-end' with 1-based integers.";
                return false;
            }

            if (start > end)
            {
                error = $"Invalid page range '{part}': start page {start} is greater than end page {end}.";
                return false;
            }

            for (var p = start; p <= end; p++)
            {
                if (!TryAddPage(p, pageCount, maxSelectedPages, selected, seen, out error))
                    return false;
            }
        }

        pages = selected;
        return true;
    }

    private static bool SelectAll(
        int pageCount, int maxSelectedPages, out IReadOnlyList<int> pages, out string? error)
    {
        if (pageCount > maxSelectedPages)
        {
            pages = [];
            error = $"Document has {pageCount} page(s), exceeding the per-call limit of {maxSelectedPages}. " +
                    $"Specify a narrower range in 'pages' (e.g. '1-{maxSelectedPages}').";
            return false;
        }

        var list = new int[pageCount];
        for (var i = 0; i < pageCount; i++) list[i] = i + 1;
        pages = list;
        error = null;
        return true;
    }

    private static bool TryAddPage(
        int page,
        int pageCount,
        int maxSelectedPages,
        List<int> selected,
        HashSet<int> seen,
        out string? error)
    {
        if (page < 1 || page > pageCount)
        {
            error = $"Page {page} is out of range (document has {pageCount} page(s)).";
            return false;
        }

        if (seen.Add(page))
        {
            if (selected.Count >= maxSelectedPages)
            {
                error = $"Selection exceeds the per-call limit of {maxSelectedPages} page(s).";
                return false;
            }

            selected.Add(page);
        }

        error = null;
        return true;
    }
}
