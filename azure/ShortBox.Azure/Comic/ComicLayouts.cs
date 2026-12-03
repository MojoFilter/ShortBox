namespace ShortBox.Azure.Comic;

// Plain value types so the loading animation's timeline has no dependency on MAUI and can be unit tested.

public readonly record struct ComicPoint(double X, double Y)
{
    public static ComicPoint Lerp(ComicPoint from, ComicPoint to, double t) =>
        new(from.X + (to.X - from.X) * t, from.Y + (to.Y - from.Y) * t);
}

public readonly record struct ComicRect(double X, double Y, double Width, double Height)
{
    public double Right => X + Width;

    public double Bottom => Y + Height;

    public double Area => Width * Height;
}

/// <summary>What the figure's speech balloon says.</summary>
public enum ComicGlyph
{
    Dots,
    Bang,
}

/// <summary>One page's panels (in page coordinates), the panel the figure stands in, and what it says.</summary>
public sealed record ComicLayout(ComicRect[] Panels, int FigurePanel, ComicGlyph Glyph);

public static class ComicLayouts
{
    public const double PageWidth = 90;

    public const double PageHeight = 126;

    /// <summary>The pages the animation draws, in turn, before it loops back to the first.</summary>
    public static IReadOnlyList<ComicLayout> All { get; } =
    [
        // A wide splash over two columns.
        new ComicLayout([new(5, 5, 80, 46), new(5, 55, 38, 66), new(47, 55, 38, 66)], FigurePanel: 0, ComicGlyph.Bang),

        // Four equal panels.
        new ComicLayout([new(5, 5, 38, 56), new(47, 5, 38, 56), new(5, 65, 38, 56), new(47, 65, 38, 56)], FigurePanel: 3, ComicGlyph.Dots),

        // A tall panel beside two short ones.
        new ComicLayout([new(5, 5, 38, 116), new(47, 5, 38, 56), new(47, 65, 38, 56)], FigurePanel: 0, ComicGlyph.Dots),

        // Three strips.
        new ComicLayout([new(5, 5, 80, 36), new(5, 45, 80, 36), new(5, 85, 80, 36)], FigurePanel: 1, ComicGlyph.Bang),
    ];
}
