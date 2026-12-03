namespace ShortBox.Azure.Comic;

/// <summary>
/// Where the loading animation is at one instant: a pencil fills the panels of a comic page one at a time, a little figure
/// appears in one with a speech balloon, and the page turns. Everything the drawing needs is here as plain numbers, so the
/// pacing can be tested without a canvas.
/// </summary>
/// <param name="Seconds">The time sampled, wrapped into one loop.</param>
/// <param name="PageIndex">Which of <see cref="ComicLayouts.All"/> is being drawn.</param>
/// <param name="Outline">0 to 1: how far the panel borders have been drawn.</param>
/// <param name="FilledPanels">Panels before this index are completely filled.</param>
/// <param name="ActivePanel">The panel being filled, or -1.</param>
/// <param name="ActiveFill">0 to 1: how much of the active panel is filled.</param>
/// <param name="PencilVisible">Whether the pencil is on the page (otherwise it is resting off it).</param>
/// <param name="Pencil">The pencil's tip in page coordinates.</param>
/// <param name="Figure">0 to a little over 1 (it overshoots): the figure's size as it pops in.</param>
/// <param name="Balloon">0 to a little over 1: the balloon's size as it pops in.</param>
/// <param name="GlyphProgress">0 to 1: how much of what the balloon says has appeared.</param>
/// <param name="Turn">0 to 1: how far the finished page has turned.</param>
public readonly record struct ComicFrame(
    double Seconds,
    int PageIndex,
    ComicLayout Layout,
    double Outline,
    int FilledPanels,
    int ActivePanel,
    double ActiveFill,
    bool PencilVisible,
    ComicPoint Pencil,
    double Figure,
    double Balloon,
    double GlyphProgress,
    double Turn);

public static class ComicTimeline
{
    public const double OutlineSeconds = 0.5;

    /// <summary>For the pencil's moves between panels and filling them, the filling shared out by area.</summary>
    public const double FillSeconds = 3.6;

    public const double FigureSeconds = 1.2;

    public const double TurnSeconds = 0.7;

    public const double PageSeconds = OutlineSeconds + FillSeconds + FigureSeconds + TurnSeconds;

    /// <summary>The time the whole animation takes before it is back at the start. It loops without a visible seam.</summary>
    public static double LoopSeconds => PageSeconds * ComicLayouts.All.Count;

    /// <summary>How fast the pencil moves between panels, in page units a second (it fills at around 450).</summary>
    private const double TravelSpeed = 350;
    private const double PencilExitSeconds = 0.4;
    private const double FigurePopSeconds = 0.35;
    private const double BalloonDelaySeconds = 0.3;
    private const double BalloonPopSeconds = 0.25;
    private const double GlyphDelaySeconds = 0.55;
    private const double GlyphSeconds = 0.45;

    /// <summary>The height of one pencil stroke across a panel.</summary>
    private const double StrokeHeight = 9;

    /// <summary>The end of each stroke the pencil spends gliding down to the next one, with its stroke already filled.</summary>
    private const double TurnShare = 0.15;

    /// <summary>Where the pencil waits, off the bottom right of the page.</summary>
    public static ComicPoint PencilRest { get; } = new(ComicLayouts.PageWidth + 40, ComicLayouts.PageHeight + 20);

    public static ComicFrame Sample(double seconds)
    {
        var loop = LoopSeconds;
        var t = double.IsFinite(seconds) ? seconds % loop : 0;
        if (t < 0)
        {
            t += loop;
        }

        var pageIndex = Math.Min((int)(t / PageSeconds), ComicLayouts.All.Count - 1);
        var local = t - pageIndex * PageSeconds;
        var layout = ComicLayouts.All[pageIndex];
        var panels = layout.Panels;

        double outline = 0, activeFill = 0, figure = 0, balloon = 0, glyph = 0, turn = 0;
        int filled = 0, active = -1;
        var pencilVisible = false;
        var pencil = PencilRest;

        if (local < OutlineSeconds)
        {
            outline = local / OutlineSeconds;
        }
        else
        {
            outline = 1;
            var phase = local - OutlineSeconds;
            if (phase < FillSeconds)
            {
                pencilVisible = true;
                SampleFill(panels, phase, out filled, out activeFill, out pencil);
                active = filled;
            }
            else
            {
                filled = panels.Length;
                phase -= FillSeconds;
                if (phase < FigureSeconds)
                {
                    var exit = Clamp01(phase / PencilExitSeconds);
                    pencilVisible = exit < 1;
                    pencil = ComicPoint.Lerp(PencilAt(panels[^1], 1), PencilRest, exit * exit);
                    figure = EaseOutBack(phase / FigurePopSeconds);
                    balloon = EaseOutBack((phase - BalloonDelaySeconds) / BalloonPopSeconds);
                    glyph = Clamp01((phase - GlyphDelaySeconds) / GlyphSeconds);
                }
                else
                {
                    figure = balloon = glyph = 1;
                    turn = Smooth((phase - FigureSeconds) / TurnSeconds);
                }
            }
        }

        return new ComicFrame(t, pageIndex, layout, outline, filled, active, activeFill, pencilVisible, pencil, figure, balloon, glyph, turn);
    }

    /// <summary>The strokes it takes to fill a panel: one pass back and forth across it per <see cref="StrokeHeight"/>.</summary>
    public static int StrokeCount(ComicRect panel) => Math.Max(3, (int)Math.Ceiling(panel.Height / StrokeHeight));

    /// <summary>
    /// How much of a panel is filled at <paramref name="fill"/> (0 to 1): the strokes completed from the top, and how far
    /// along the next one is. Strokes alternate direction, left to right first, so the pencil zigzags down the panel.
    /// </summary>
    public static (int Strokes, double Along) FillProgress(ComicRect panel, double fill)
    {
        var position = Clamp01(fill) * StrokeCount(panel);
        var strokes = (int)position;
        return (strokes, Math.Min(1, (position - strokes) / (1 - TurnShare)));
    }

    /// <summary>
    /// Where the pencil's tip is when <paramref name="panel"/> is <paramref name="fill"/> (0 to 1) filled. Each stroke runs
    /// across the panel and then the pencil glides down to the start of the next, so it never jumps.
    /// </summary>
    public static ComicPoint PencilAt(ComicRect panel, double fill)
    {
        var count = StrokeCount(panel);
        var position = Clamp01(fill) * count;
        var stroke = Math.Min((int)position, count - 1);
        var progress = position - stroke;
        var along = Math.Min(1, progress / (1 - TurnShare));
        var rowHeight = panel.Height / count;

        var y = panel.Y + (stroke + 0.5) * rowHeight;
        if (stroke < count - 1)
        {
            y += rowHeight * Smooth((progress - (1 - TurnShare)) / TurnShare);
        }

        var x = stroke % 2 == 0 ? panel.X + along * panel.Width : panel.Right - along * panel.Width;
        return new ComicPoint(x, y);
    }

    /// <summary>
    /// Each panel gets a move from where the pencil was (rest, or the end of the last panel) to where it starts, then its
    /// fill. The moves take what they take at <see cref="TravelSpeed"/>, and what is left of <see cref="FillSeconds"/> is
    /// shared out by area, so the pencil fills at the same speed in every panel.
    /// </summary>
    private static void SampleFill(ComicRect[] panels, double phase, out int panel, out double fill, out ComicPoint pencil)
    {
        var travelTotal = 0.0;
        var totalArea = 0.0;
        for (var i = 0; i < panels.Length; i++)
        {
            travelTotal += TravelSeconds(panels, i);
            totalArea += panels[i].Area;
        }

        var fillSeconds = FillSeconds - travelTotal;
        var start = 0.0;
        for (panel = 0; panel < panels.Length - 1; panel++)
        {
            var slot = TravelSeconds(panels, panel) + fillSeconds * panels[panel].Area / totalArea;
            if (phase < start + slot)
            {
                break;
            }

            start += slot;
        }

        var travel = TravelSeconds(panels, panel);
        var local = phase - start;
        if (local < travel)
        {
            fill = 0;
            pencil = ComicPoint.Lerp(PencilBefore(panels, panel), PencilAt(panels[panel], 0), Smooth(local / travel));
        }
        else
        {
            fill = Clamp01((local - travel) / (fillSeconds * panels[panel].Area / totalArea));
            pencil = PencilAt(panels[panel], fill);
        }
    }

    private static ComicPoint PencilBefore(ComicRect[] panels, int panel) =>
        panel == 0 ? PencilRest : PencilAt(panels[panel - 1], 1);

    private static double TravelSeconds(ComicRect[] panels, int panel) =>
        Distance(PencilBefore(panels, panel), PencilAt(panels[panel], 0)) / TravelSpeed;

    private static double Distance(ComicPoint a, ComicPoint b) => Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y));

    private static double Clamp01(double value) => Math.Clamp(value, 0, 1);

    private static double Smooth(double value)
    {
        var t = Clamp01(value);
        return t * t * (3 - 2 * t);
    }

    /// <summary>Rises past 1 and settles back: a pop.</summary>
    private static double EaseOutBack(double value)
    {
        const double overshoot = 1.70158;
        var t = Clamp01(value) - 1;
        return 1 + (overshoot + 1) * t * t * t + overshoot * t * t;
    }
}
