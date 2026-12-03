using System.Xml.Linq;

namespace ShortBox.Services;

public record ComicInfo(string Series, string? Number, int? PageCount);

public interface IComicInfoReader
{
    Task<ComicInfo> ReadAsync(Stream infoStream, CancellationToken cancellationToken);
}

internal class ComicInfoReader : IComicInfoReader 
{
    public async Task<ComicInfo> ReadAsync(Stream infoStream, CancellationToken cancellationToken)
    {
        var info = await XDocument.LoadAsync(infoStream, LoadOptions.None, cancellationToken);
        return new(
            SanitizeSeries((string?)info.ValueOfDescendant("Series") ?? string.Empty),
            (string?)info.ValueOfDescendant("Number"),
            (int?)info.ValueOfDescendant("PageCount"));
    }

    // The old "(?<title>) \(.+\)" pattern had an empty title group, so "Foo (2026)" came back as "".
    private static string SanitizeSeries(string series) => ComicNames.NormalizeSeries(series);
}

internal static class FolderBookStoreExtensions
{
    public static XElement? ValueOfDescendant(this XDocument doc, XName name) => doc.Descendants(name).FirstOrDefault();
}
