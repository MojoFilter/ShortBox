namespace ShortBox.Azure.Zoom;

/// <summary>
/// Options controlling how wide double-page spreads and horizontal zoom cues behave in the reader.
/// </summary>
public readonly record struct SpreadOptions(
    bool AutoZoomWideSpreads,
    bool PreviewFullSpreadFirst,
    bool ShowPositionBar,
    bool ShowEdgeHints,
    bool PanBeforeTurningPage)
{
    public static SpreadOptions Default => new(
        AutoZoomWideSpreads: true,
        PreviewFullSpreadFirst: true,
        ShowPositionBar: true,
        ShowEdgeHints: true,
        PanBeforeTurningPage: true);
}

/// <summary>
/// What the on-page zoom indicators should draw for the current viewport, derived from <see cref="ZoomGeometry.VisibleRect"/>.
/// </summary>
public readonly record struct SpreadIndicatorState(
    bool IsHorizontallyZoomed,
    bool HasOffscreenLeft,
    bool HasOffscreenRight,
    double ThumbStart,
    double ThumbWidth)
{
    public static SpreadIndicatorState Hidden => new(false, false, false, 0, 1);
}

/// <summary>
/// Pure rules for wide double-page spreads: deciding whether a page is a spread worth zooming on the current screen,
/// which half to open on, stepping horizontally across a zoomed page before turning to the next page, and computing the
/// viewport indicator geometry. Free of MAUI types so every rule is unit tested.
/// </summary>
public static class WideSpread
{
    /// <summary>
    /// Minimum width/height ratio of an image to count as a double-page spread. Standard comic pages sit around 0.65;
    /// two-page spreads sit around 1.25–1.50.
    /// </summary>
    public const double SpreadAspectThreshold = 1.1;

    /// <summary>
    /// Minimum ratio between the image aspect and the viewport aspect before auto-zooming helps. On a wide landscape
    /// window where the spread already fills the screen height, auto-zooming would only crop it unnecessarily.
    /// </summary>
    public const double MinAspectGain = 1.25;

    /// <summary>Normalized slack at the left/right edges so float noise never keeps an edge hint lit.</summary>
    public const double EdgeTolerance = 0.02;

    /// <summary>Fraction of the current viewport width moved per horizontal step when multiple steps are needed.</summary>
    private const double StepOverlapFraction = 0.9;

    /// <summary>
    /// If a step would leave less than this fraction of a viewport width remaining to the edge, snap all the way to the
    /// edge instead of requiring an extra tiny tap.
    /// </summary>
    private const double SnapEdgeThreshold = 0.35;

    public static ZoomRect LeftHalf => new(0, 0, 0.5, 1);

    public static ZoomRect RightHalf => new(0.5, 0, 0.5, 1);

    /// <summary>Whether the image itself is wider than a single comic page.</summary>
    public static bool IsSpreadImage(double? contentAspectRatio) =>
        contentAspectRatio is double ratio
        && double.IsFinite(ratio)
        && ratio >= SpreadAspectThreshold;

    /// <summary>
    /// Whether this image is a wide spread that benefits from auto-zooming in <paramref name="view"/> (e.g. a double-page
    /// spread on a portrait phone or tablet, but not on a wide landscape monitor where the whole spread already fits).
    /// </summary>
    public static bool IsWideSpread(double? contentAspectRatio, ZoomSize view)
    {
        if (view.IsEmpty || !IsSpreadImage(contentAspectRatio))
        {
            return false;
        }

        var viewAspect = view.Width / view.Height;
        return contentAspectRatio!.Value / viewAspect >= MinAspectGain;
    }

    /// <summary>
    /// The normalized half of the spread to focus first: left half when entering forward (or opening a book), right half
    /// when paging backwards into the spread.
    /// </summary>
    public static ZoomRect InitialHalf(bool enteredFromEnd) => enteredFromEnd ? RightHalf : LeftHalf;

    /// <summary>
    /// Computes the next horizontal viewport rectangle when advancing (<paramref name="forward"/> = true) or going back
    /// across a horizontally zoomed page. Returns false when the full width is already visible or the viewport is already
    /// at the requested edge, meaning the caller should turn to the next/previous page instead.
    /// </summary>
    public static bool TryStep(ZoomRect visible, bool forward, out ZoomRect target)
    {
        var width = Math.Clamp(Finite(visible.Width), 0, 1);
        var height = Math.Clamp(Finite(visible.Height), 0, 1);
        var x = Math.Clamp(Finite(visible.X), 0, Math.Max(0, 1 - width));
        var y = Math.Clamp(Finite(visible.Y), 0, Math.Max(0, 1 - height));

        if (width <= 0 || height <= 0 || width >= 1 - EdgeTolerance)
        {
            target = default;
            return false;
        }

        var right = x + width;
        if (forward)
        {
            if (right >= 1 - EdgeTolerance)
            {
                target = default;
                return false;
            }

            var maxX = 1 - width;
            var nextX = Math.Min(x + width * StepOverlapFraction, maxX);
            if (maxX - nextX <= width * SnapEdgeThreshold)
            {
                nextX = maxX;
            }

            target = new ZoomRect(nextX, y, width, height);
            return true;
        }
        else
        {
            if (x <= EdgeTolerance)
            {
                target = default;
                return false;
            }

            var nextX = Math.Max(0, x - width * StepOverlapFraction);
            if (nextX <= width * SnapEdgeThreshold)
            {
                nextX = 0;
            }

            target = new ZoomRect(nextX, y, width, height);
            return true;
        }
    }

    /// <summary>Computes the bar and edge-arrow state from <see cref="ZoomGeometry.VisibleRect"/>.</summary>
    public static SpreadIndicatorState IndicatorFor(ZoomRect visible)
    {
        var width = Math.Clamp(Finite(visible.Width), 0, 1);
        var start = Math.Clamp(Finite(visible.X), 0, Math.Max(0, 1 - width));
        if (width <= 0 || width >= 1 - EdgeTolerance)
        {
            return SpreadIndicatorState.Hidden;
        }

        var right = start + width;
        return new SpreadIndicatorState(
            IsHorizontallyZoomed: true,
            HasOffscreenLeft: start > EdgeTolerance,
            HasOffscreenRight: right < 1 - EdgeTolerance,
            ThumbStart: start,
            ThumbWidth: width);
    }

    private static double Finite(double value) => double.IsFinite(value) ? value : 0;
}
