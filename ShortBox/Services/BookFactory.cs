namespace ShortBox.Services;

public interface IBookFactory
{
    Task<Book> CreateFromInfoAsync(string fileName, IArchiveReader reader, CancellationToken cancellationToken);
}

internal class BookFactory : IBookFactory 
{
    public BookFactory(IComicInfoReader comicInfoReader, IComicFileNameParser parser)
    {
        _comicInfoReader = comicInfoReader;
        _parser = parser;
    }

    public async Task<Book> CreateFromInfoAsync(string fileName, IArchiveReader reader, CancellationToken cancellationToken)
    {
        var book = new Book()
        {
            Id = BookId.Empty,
            FileName = Path.GetFileName(fileName),
            Added = DateTime.Now,
            Modified = DateTime.Now
        };
        using var stream = await reader.GetInfoStreamAsync(fileName);
        if (stream is Stream)
        {
            var info = await _comicInfoReader.ReadAsync(stream, cancellationToken);
            (book.Series, book.Number, book.PageCount) =
                (info.Series, info.Number, info.PageCount);
        }
        var parsed = _parser.Parse(book.FileName);
        var fileSeries = ComicNames.NormalizeSeries(parsed.Series);
        var series = ComicNames.NormalizeSeries(book.Series);
        book.Series = series.Length == 0 ? fileSeries : ReconcileSeries(series, fileSeries);
        book.Number = ComicNames.NormalizeNumber(book.Number) ?? ComicNames.NormalizeNumber(parsed.Number);
        return book;
    }

    /// <summary>
    /// ComicInfo is inconsistent within a run: issue 1 of "Wolverine - Paradise" says "Wolverine: Paradise" but
    /// issue 2 just says "Wolverine", which would file it under the main Wolverine series. When the file name's series
    /// extends the ComicInfo one, keep the ComicInfo spelling and add the subtitle in the same "Series: Subtitle" form.
    /// </summary>
    internal static string ReconcileSeries(string comicInfoSeries, string fileNameSeries)
    {
        var info = comicInfoSeries.Trim();
        var file = fileNameSeries.Trim();
        if (info.Length == 0
            || file.Length <= info.Length
            || !file.StartsWith(info, StringComparison.OrdinalIgnoreCase)
            || !(char.IsWhiteSpace(file[info.Length]) || file[info.Length] is '-' or ':'))
        {
            return info; // identical, unrelated, or the file name merely shares a word prefix ("Wolverine" / "Wolverines")
        }

        var subtitle = file[info.Length..].TrimStart(' ', '-', ':', '–');
        return subtitle.Length == 0 ? info : $"{info}: {subtitle}";
    }

    private readonly IComicInfoReader _comicInfoReader;
    private readonly IComicFileNameParser _parser;
}
