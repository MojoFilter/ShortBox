namespace ShortBox.Azure;

/// <summary>
/// The rules of the flip page turn, as a function of one number: the position, how far through the book the reader is, in pages.
/// 3.0 is page 3 at rest, 3.4 is page 3 swung 40% of the way over onto page 4. A finger drag sets the position directly and a
/// tap animates it to the next whole number, so both are the same picture. Page <c>k</c> hinges on its left edge and is turned by
/// <c>position - k</c> (0 to 1), which is how far it has swung; pages with a lower number lie on top of those with a higher one.
/// </summary>
public static class PageFlip
{
    /// <summary>How dark the page turning over gets, at the end of its swing (0 to 1).</summary>
    public const double TurnedShade = 0.55;

    /// <summary>How dark the page beneath the turning one starts, lightening as it is uncovered (0 to 1).</summary>
    public const double UncoveredShade = 0.35;

    /// <summary>A release at least this fast, in pages per second, turns the page whatever the distance.</summary>
    public const double FlickPagesPerSecond = 1.5;

    /// <summary>How far page <paramref name="page"/> has swung over, 0 (flat, in place) to 1 (all the way over).</summary>
    public static double Turned(int page, double position) => Math.Clamp(position - page, 0, 1);

    /// <summary>The rotation about the page's left edge, in degrees (negative swings the free edge towards the reader).</summary>
    public static double RotationY(int page, double position) => -180 * Turned(page, position);

    /// <summary>
    /// How dark to lay the page: darker as it turns away, and while it is being uncovered by the page above it (which keeps it
    /// in shadow until that page has gone). 0 is no shade.
    /// </summary>
    public static double Shade(int page, double position)
    {
        var own = Turned(page, position) * TurnedShade;
        var uncovered = page > 0 ? (1 - Turned(page - 1, position)) * UncoveredShade : 0;
        return Math.Max(own, uncovered);
    }

    /// <summary>The whole page that is nearest to <paramref name="position"/>: the middle of the three pages worth keeping at hand.</summary>
    public static int Centre(double position) => (int)Math.Round(position, MidpointRounding.AwayFromZero);

    /// <summary>
    /// Where the position is, after the finger has moved <paramref name="travelX"/> (positive is to the right, which turns back
    /// to the previous page) from <paramref name="origin"/>. A page is dragged across the width of the view.
    /// </summary>
    public static double PositionAfterDrag(double origin, double travelX, double width, int pageCount) =>
        width <= 0 ? origin : Math.Clamp(origin - travelX / width, 0, Math.Max(pageCount - 1, 0));

    /// <summary>Turns a finger's sideways speed (units per second, negative to the left) into pages per second (positive is forward).</summary>
    public static double Velocity(double velocityX, double width) => width <= 0 ? 0 : -velocityX / width;

    /// <summary>
    /// The page to settle on when the finger lifts at <paramref name="position"/> moving at <paramref name="pagesPerSecond"/>.
    /// A flick goes the way it was flicked; a slow release goes to the nearer page. Never more than the one page away.
    /// </summary>
    public static int Settle(double position, double pagesPerSecond, int pageCount)
    {
        var last = Math.Max(pageCount - 1, 0);
        var target = Math.Abs(pagesPerSecond) >= FlickPagesPerSecond
            ? (int)(pagesPerSecond > 0 ? Math.Ceiling(position) : Math.Floor(position))
            : Centre(position);
        return Math.Clamp(target, 0, last);
    }

    /// <summary>How long to take to move <paramref name="pages"/> pages, in milliseconds: shorter for the rest of a drag than for a tap.</summary>
    public static int DurationMs(double pages) => (int)Math.Clamp(120 + 240 * Math.Abs(pages), 120, 360);
}
