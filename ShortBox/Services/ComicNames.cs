using System.Text.RegularExpressions;

namespace ShortBox.Services;

/// <summary>
/// One canonical form for series names and issue numbers, whether they came from ComicInfo or a file name:
/// <c>Series: Subtitle</c>, no trailing "(2026)", and issue numbers without padding ("003" and "01" are "3" and "1").
/// </summary>
public static partial class ComicNames
{
    public static string NormalizeSeries(string? series)
    {
        if (string.IsNullOrWhiteSpace(series))
        {
            return string.Empty;
        }
        var name = Whitespace().Replace(series, " ").Trim();
        name = TrailingYear().Replace(name, string.Empty).TrimEnd();

        // File names can't hold a colon, so scene releases write "Series - Subtitle". Only the first separator is the
        // subtitle (and only when ComicInfo hasn't already used a colon): "Alien: King Killer - Part 2" stays as is.
        return name.Contains(':') ? name : Dash().Replace(name, ": ", 1);
    }

    /// <summary>Strips padding and "#". Returns null for "no number" (empty, or the "[nn]" some scene releases use for one-shots).</summary>
    public static string? NormalizeNumber(string? number)
    {
        var trimmed = number?.Trim().TrimStart('#').Trim();
        return string.IsNullOrEmpty(trimmed) || trimmed.Equals("[nn]", StringComparison.OrdinalIgnoreCase)
            ? null
            : LeadingZeros().Replace(trimmed, string.Empty);
    }

    /// <summary>Spelling-insensitive identity of a series: "Wade Wilson - Deadpool" and "wade wilson: deadpool" share one.</summary>
    public static string SeriesKey(string series) => NonAlphanumeric().Replace(series.ToLowerInvariant(), string.Empty);

    /// <summary>
    /// Returns the spelling the library already uses for this series (first seen wins), or the series itself when it's new.
    /// <paramref name="known"/> maps <see cref="SeriesKey"/> to a spelling and is updated with new series.
    /// </summary>
    public static string UseKnownSpelling(string series, IDictionary<string, string> known)
    {
        if (series.Length == 0)
        {
            return series;
        }
        var key = SeriesKey(series);
        if (known.TryGetValue(key, out var existing))
        {
            return existing;
        }
        known[key] = series;
        return series;
    }

    /// <summary>Orders issues by value, so "2" comes before "10" and "1.HU" sits next to "1". Unnumbered issues go first.</summary>
    public static IEnumerable<Book> InIssueOrder(IEnumerable<Book> books) =>
        books
            .OrderBy(b => NumericPart(b.Number))
            .ThenBy(b => b.Number, StringComparer.OrdinalIgnoreCase)
            .ThenBy(b => b.FileName, StringComparer.OrdinalIgnoreCase);

    private static double NumericPart(string? number) =>
        LeadingNumber().Match(number ?? string.Empty) is { Success: true } m
            ? double.Parse(m.Value, System.Globalization.CultureInfo.InvariantCulture)
            : double.MinValue;

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();

    [GeneratedRegex(@"\s*\((19|20)\d{2}\)$")]
    private static partial Regex TrailingYear();

    [GeneratedRegex(@"\s+[-–—]\s+")]
    private static partial Regex Dash();

    [GeneratedRegex(@"^0+(?=\d)")]
    private static partial Regex LeadingZeros();

    [GeneratedRegex(@"^\d+(\.\d+)?")]
    private static partial Regex LeadingNumber();

    [GeneratedRegex(@"[^a-z0-9]")]
    private static partial Regex NonAlphanumeric();
}
