using System.Text.RegularExpressions;

namespace ShortBox.Services;

public interface IComicFileNameParser
{
    ComicFileNameParserResult Parse(string fileName);
}

public record ComicFileNameParserResult(string Series, string? Number)
{
    public static ComicFileNameParserResult Empty { get; } = new(string.Empty, default);
}

/// <summary>
/// Parses scene-style names such as <c>Punisher Vs. Spider-Man 001 (2026) (Digital) (Shan-Empire).cbz</c>.
/// The issue number is the first token that is followed by a parenthesised group (or the end of the name), so the
/// series itself may contain periods, digits (<c>Generation X-23</c>, <c>1776</c>) and apostrophes.
/// </summary>
internal partial class ComicFileNameParser : IComicFileNameParser
{
    public ComicFileNameParserResult Parse(string fileName)
    {
        var name = ArchiveExtension().Replace(fileName.Trim(), string.Empty);
        if (IssueNumber().Match(name) is { Success: true } match)
        {
            return new(match.Groups["series"].Value.Trim(), match.Groups["number"].Value);
        }

        // No issue number (a graphic novel, say): everything before the first tag group is the series.
        var series = name.Split(" (", 2)[0].Trim();
        return series.Length == 0 ? ComicFileNameParserResult.Empty : new(series, default);
    }

    [GeneratedRegex(@"\.(cbz|cbr|cb7|cbt|zip|rar)$", RegexOptions.IgnoreCase)]
    private static partial Regex ArchiveExtension();

    // Lazy series so the first number that is followed by a tag group or the end wins:
    // "The End 2099 004 (2026)" -> series "The End 2099", number "004". The group opener may be mistyped
    // (")2026)" turns up in the wild), hence any bracket character.
    [GeneratedRegex(@"^(?<series>.+?)\s+#?(?<number>\d+(?:\.\w+)?)\s*(?:[()\[]|$)")]
    private static partial Regex IssueNumber();
}
