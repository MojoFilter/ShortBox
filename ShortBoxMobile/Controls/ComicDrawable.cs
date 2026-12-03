using Microsoft.Maui.Graphics;
using ShortBox.Azure.Comic;

namespace ShortBoxMobile;

/// <summary>
/// Draws a little comic book whose page is filled in by a pencil, panel by panel, then gets a figure with a speech balloon
/// before the page turns. What happens when is decided by <see cref="ComicTimeline"/>; this only paints one instant of it.
/// </summary>
public sealed class ComicDrawable : IDrawable
{
    /// <summary>The size of the drawing's own coordinate space. It is scaled to fit whatever it is given.</summary>
    public const float WorldWidth = 134;
    public const float WorldHeight = 158;

    private const float PageX = 14;
    private const float PageY = 14;

    private static readonly Color Ink = Color.FromArgb("#25252E");
    private static readonly Color Paper = Color.FromArgb("#F6EEDC");
    private static readonly Color Cover = Color.FromArgb("#8C2F39");
    private static readonly Color CoverEdge = Color.FromArgb("#5E1D26");

    private static readonly Color[] PanelColors =
    [
        Color.FromArgb("#E4572E"),
        Color.FromArgb("#F2A93B"),
        Color.FromArgb("#3FB0A5"),
        Color.FromArgb("#5B8DEF"),
        Color.FromArgb("#9B6BCC"),
        Color.FromArgb("#7BC96F"),
    ];

    /// <summary>Where the animation is, in seconds. <see cref="ComicTimeline"/> wraps it into one loop.</summary>
    public double Seconds { get; set; }

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        var frame = ComicTimeline.Sample(this.Seconds);

        canvas.SaveState();
        canvas.ClipRectangle(dirtyRect);
        var scale = Math.Min(dirtyRect.Width / WorldWidth, dirtyRect.Height / WorldHeight);
        canvas.Translate(
            dirtyRect.X + (dirtyRect.Width - WorldWidth * scale) / 2,
            dirtyRect.Y + (dirtyRect.Height - WorldHeight * scale) / 2);
        canvas.Scale(scale, scale);

        DrawBook(canvas);
        DrawTurningPage(canvas, frame);
        if (frame.PencilVisible)
        {
            DrawPencil(canvas, frame);
        }

        canvas.RestoreState();
    }

    private static void DrawBook(ICanvas canvas)
    {
        canvas.FillColor = Cover;
        canvas.FillRoundedRectangle(6, 6, 110, 146, 4);
        canvas.StrokeColor = CoverEdge;
        canvas.StrokeSize = 1.5f;
        canvas.DrawLine(12, 8, 12, 150);

        // The pages beneath, seen as a stack, and the blank one the next page will be drawn on.
        canvas.FillColor = Color.FromArgb("#D8CDB5");
        canvas.FillRectangle(PageX + 3, PageY + 3, (float)ComicLayouts.PageWidth, (float)ComicLayouts.PageHeight);
        canvas.FillColor = Color.FromArgb("#E8DFCA");
        canvas.FillRectangle(PageX + 1.5f, PageY + 1.5f, (float)ComicLayouts.PageWidth, (float)ComicLayouts.PageHeight);
        canvas.FillColor = Paper;
        canvas.FillRectangle(PageX, PageY, (float)ComicLayouts.PageWidth, (float)ComicLayouts.PageHeight);
    }

    /// <summary>The page being drawn on. Turning it folds it toward the spine on its left edge, darkening as it goes edge-on.</summary>
    private static void DrawTurningPage(ICanvas canvas, ComicFrame frame)
    {
        var angle = frame.Turn * Math.PI / 2;
        var width = (float)Math.Cos(angle);
        if (width < 0.001f)
        {
            return;
        }

        canvas.SaveState();
        canvas.Translate(PageX, PageY);
        canvas.Scale(width, 1);
        canvas.ClipRectangle(0, 0, (float)ComicLayouts.PageWidth, (float)ComicLayouts.PageHeight);
        DrawPage(canvas, frame);
        if (frame.Turn > 0)
        {
            canvas.FillColor = Colors.Black.WithAlpha((float)(0.4 * Math.Sin(angle)));
            canvas.FillRectangle(0, 0, (float)ComicLayouts.PageWidth, (float)ComicLayouts.PageHeight);
        }

        canvas.RestoreState();
    }

    private static void DrawPage(ICanvas canvas, ComicFrame frame)
    {
        canvas.FillColor = Paper;
        canvas.FillRectangle(0, 0, (float)ComicLayouts.PageWidth, (float)ComicLayouts.PageHeight);

        var panels = frame.Layout.Panels;
        for (var i = 0; i < panels.Length; i++)
        {
            var panel = panels[i];
            canvas.FillColor = PanelColor(frame.PageIndex, i);
            if (i < frame.FilledPanels)
            {
                canvas.FillRectangle(R(panel));
            }
            else if (i == frame.ActivePanel)
            {
                FillPartially(canvas, panel, frame.ActiveFill);
            }
        }

        if (frame.Figure > 0)
        {
            DrawFigureAndBalloon(canvas, frame, panels[frame.Layout.FigurePanel]);
        }

        // Borders last, over the fill and anything that stretches to the panel's edge.
        canvas.StrokeColor = Ink;
        canvas.StrokeSize = 1.3f;
        canvas.StrokeLineJoin = LineJoin.Round;
        canvas.StrokeLineCap = LineCap.Round;
        const double stagger = 0.15;
        for (var i = 0; i < panels.Length; i++)
        {
            var progress = Math.Clamp(frame.Outline * (1 + stagger * (panels.Length - 1)) - stagger * i, 0, 1);
            if (progress > 0)
            {
                DrawOutline(canvas, panels[i], progress);
            }
        }
    }

    /// <summary>Colors the panel in whole strokes from the top, and the part of the next one the pencil has reached.</summary>
    private static void FillPartially(ICanvas canvas, ComicRect panel, double fill)
    {
        var (strokes, along) = ComicTimeline.FillProgress(panel, fill);
        var count = ComicTimeline.StrokeCount(panel);
        var rowHeight = (float)panel.Height / count;
        var x = (float)panel.X;
        var width = (float)panel.Width;

        if (strokes > 0)
        {
            canvas.FillRectangle(x, (float)panel.Y, width, rowHeight * strokes);
        }

        if (strokes < count && along > 0)
        {
            var reached = width * (float)along;
            var y = (float)panel.Y + rowHeight * strokes;
            canvas.FillRectangle(strokes % 2 == 0 ? x : x + width - reached, y, reached, rowHeight);
        }
    }

    /// <summary>Draws a panel's border as far as <paramref name="progress"/> (0 to 1) of the way around, from the top left.</summary>
    private static void DrawOutline(ICanvas canvas, ComicRect panel, double progress)
    {
        ReadOnlySpan<PointF> corners =
        [
            new((float)panel.X, (float)panel.Y),
            new((float)panel.Right, (float)panel.Y),
            new((float)panel.Right, (float)panel.Bottom),
            new((float)panel.X, (float)panel.Bottom),
        ];

        var remaining = progress * 2 * (panel.Width + panel.Height);
        var path = new PathF(corners[0]);
        for (var i = 0; i < 4 && remaining > 0; i++)
        {
            var from = corners[i];
            var to = corners[(i + 1) % 4];
            var length = Math.Abs(to.X - from.X) + Math.Abs(to.Y - from.Y);
            var share = (float)Math.Min(1, remaining / length);
            path.LineTo(from.X + (to.X - from.X) * share, from.Y + (to.Y - from.Y) * share);
            remaining -= length;
        }

        if (progress >= 1)
        {
            path.Close();
        }

        canvas.DrawPath(path);
    }

    private static void DrawPencil(ICanvas canvas, ComicFrame frame)
    {
        // A little unsteadiness while it is drawing.
        var shake = frame.ActivePanel >= 0 ? (float)Math.Sin(frame.Seconds * 47) * 0.35f : 0;

        canvas.SaveState();
        canvas.Translate(PageX + (float)frame.Pencil.X, PageY + (float)frame.Pencil.Y + shake);
        canvas.Rotate(-45);
        canvas.Scale(0.85f, 0.85f);

        // Drawn along +x with the tip at the origin.
        canvas.FillColor = Color.FromArgb("#EAC391");
        canvas.FillPath(Triangle(0, 0, 6, -2.2f, 6, 2.2f));
        canvas.FillColor = Color.FromArgb("#3A3A44");
        canvas.FillPath(Triangle(0, 0, 2, -0.75f, 2, 0.75f));
        canvas.FillColor = Color.FromArgb("#F2C230");
        canvas.FillRectangle(6, -2.2f, 20, 4.4f);
        canvas.FillColor = Color.FromArgb("#C99A12");
        canvas.FillRectangle(6, -0.5f, 20, 1);
        canvas.FillColor = Color.FromArgb("#B7BDC4");
        canvas.FillRectangle(26, -2.2f, 4, 4.4f);
        canvas.FillColor = Color.FromArgb("#E58E9A");
        canvas.FillRoundedRectangle(30, -2.2f, 4.5f, 4.4f, 1);

        canvas.StrokeColor = Ink;
        canvas.StrokeSize = 0.6f;
        canvas.DrawPath(Triangle(0, 0, 6, -2.2f, 6, 2.2f));
        canvas.DrawRectangle(6, -2.2f, 28.5f, 4.4f);
        canvas.RestoreState();
    }

    /// <summary>
    /// A figure stands in the panel and a balloon opens above or beside it. Each pops from where it is attached: the
    /// figure from its feet, the balloon from the point of its tail.
    /// </summary>
    private static void DrawFigureAndBalloon(ICanvas canvas, ComicFrame frame, ComicRect panel)
    {
        var wide = panel.Width / panel.Height > 1.5;
        var (x, y, w, h) = ((float)panel.X, (float)panel.Y, (float)panel.Width, (float)panel.Height);

        float figureHeight, figureX, baseY;
        RectF balloon;
        PointF tip, baseLeft, baseRight;
        if (wide)
        {
            figureHeight = h * 0.78f;
            figureX = x + w * 0.27f;
            baseY = y + h * 0.92f;
            balloon = new RectF(x + w * 0.48f, y + h * 0.14f, w * 0.46f, h * 0.46f);
            tip = new PointF(figureX + figureHeight * 0.22f, baseY - figureHeight * 0.85f);
            baseLeft = new PointF(balloon.X + 0.7f, balloon.Center.Y - balloon.Height * 0.12f);
            baseRight = new PointF(balloon.X + 0.7f, balloon.Center.Y + balloon.Height * 0.28f);
        }
        else
        {
            figureHeight = Math.Min(h * 0.52f, w * 1.2f);
            figureX = x + w * 0.5f;
            baseY = y + h * 0.94f;
            var top = baseY - figureHeight;
            var balloonHeight = Math.Min(h * 0.27f, 30);
            var balloonBottom = top - 5;
            balloon = new RectF(x + w * 0.08f, Math.Max(y + 3, balloonBottom - balloonHeight), w * 0.84f, balloonHeight);
            balloon.Height = Math.Min(balloon.Height, balloonBottom - balloon.Y);
            tip = new PointF(figureX + 1, top + 0.5f);
            baseLeft = new PointF(figureX - 2, balloon.Bottom - 0.7f);
            baseRight = new PointF(figureX + 4, balloon.Bottom - 0.7f);
        }

        canvas.SaveState();
        canvas.ClipRectangle(x, y, w, h);

        canvas.SaveState();
        canvas.Translate(figureX, baseY);
        canvas.Scale((float)frame.Figure, (float)frame.Figure);
        canvas.Translate(-figureX, -baseY);
        DrawFigure(canvas, frame, figureX, baseY, figureHeight);
        canvas.RestoreState();

        if (frame.Balloon > 0)
        {
            canvas.SaveState();
            canvas.Translate(tip.X, tip.Y);
            canvas.Scale((float)frame.Balloon, (float)frame.Balloon);
            canvas.Translate(-tip.X, -tip.Y);
            DrawBalloon(canvas, frame, balloon, tip, baseLeft, baseRight);
            canvas.RestoreState();
        }

        canvas.RestoreState();
    }

    private static void DrawFigure(ICanvas canvas, ComicFrame frame, float cx, float baseY, float h)
    {
        var line = Math.Max(0.9f, h * 0.05f);
        canvas.StrokeColor = Ink;
        canvas.StrokeSize = line;
        canvas.StrokeLineCap = LineCap.Round;

        var bodyTop = baseY - h * 0.64f;
        var bodyBottom = baseY - h * 0.30f;
        var shoulderY = bodyTop + h * 0.05f;

        // Legs and arms. The right arm waves.
        canvas.DrawLine(cx - h * 0.06f, bodyBottom, cx - h * 0.07f, baseY);
        canvas.DrawLine(cx + h * 0.06f, bodyBottom, cx + h * 0.07f, baseY);
        canvas.DrawLine(cx - h * 0.15f, shoulderY, cx - h * 0.24f, bodyTop + h * 0.27f);
        var wave = -Math.PI / 4 + Math.Sin(frame.Seconds * 11) * 0.35;
        canvas.DrawLine(
            cx + h * 0.15f, shoulderY,
            cx + h * 0.15f + h * 0.24f * (float)Math.Cos(wave), shoulderY + h * 0.24f * (float)Math.Sin(wave));

        canvas.FillColor = Color.FromArgb("#FFFDF5");
        canvas.FillRoundedRectangle(cx - h * 0.15f, bodyTop, h * 0.30f, bodyBottom - bodyTop, h * 0.05f);
        canvas.DrawRoundedRectangle(cx - h * 0.15f, bodyTop, h * 0.30f, bodyBottom - bodyTop, h * 0.05f);

        var headRadius = h * 0.17f;
        var headY = baseY - h + headRadius;
        canvas.FillColor = Colors.Bisque;
        canvas.FillCircle(cx, headY, headRadius);
        canvas.DrawCircle(cx, headY, headRadius);
        canvas.FillColor = Ink;
        canvas.FillCircle(cx - h * 0.06f, headY - h * 0.01f, Math.Max(0.5f, h * 0.02f));
        canvas.FillCircle(cx + h * 0.06f, headY - h * 0.01f, Math.Max(0.5f, h * 0.02f));
        canvas.StrokeSize = Math.Max(0.6f, h * 0.03f);
        canvas.DrawLine(cx - h * 0.04f, headY + h * 0.07f, cx + h * 0.04f, headY + h * 0.07f);
    }

    private static void DrawBalloon(ICanvas canvas, ComicFrame frame, RectF balloon, PointF tip, PointF baseLeft, PointF baseRight)
    {
        var balloonColor = Color.FromArgb("#FFFDF5");
        canvas.StrokeColor = Ink;
        canvas.StrokeSize = 1;
        canvas.StrokeLineJoin = LineJoin.Round;
        canvas.FillColor = balloonColor;
        canvas.FillRoundedRectangle(balloon, balloon.Height * 0.35f);
        canvas.DrawRoundedRectangle(balloon, balloon.Height * 0.35f);

        // The tail is filled first over the balloon's border where it joins, then only its two sides are stroked.
        canvas.FillColor = balloonColor;
        canvas.FillPath(Triangle(baseLeft.X, baseLeft.Y, baseRight.X, baseRight.Y, tip.X, tip.Y));
        canvas.DrawLine(baseLeft.X, baseLeft.Y, tip.X, tip.Y);
        canvas.DrawLine(baseRight.X, baseRight.Y, tip.X, tip.Y);

        canvas.FillColor = Ink;
        var centerX = balloon.Center.X;
        var centerY = balloon.Center.Y;
        switch (frame.Layout.Glyph)
        {
            case ComicGlyph.Dots:
                var radius = Math.Min(balloon.Height * 0.09f, 1.8f);
                for (var i = 0; i < 3; i++)
                {
                    var pop = (float)Math.Clamp(frame.GlyphProgress * 3 - i, 0, 1);
                    canvas.FillCircle(centerX + (i - 1) * radius * 3.2f, centerY, radius * pop);
                }

                break;

            case ComicGlyph.Bang:
                var pop2 = (float)frame.GlyphProgress;
                var size = Math.Min(balloon.Height, 30);
                canvas.StrokeSize = Math.Max(1.2f, size * 0.09f);
                canvas.DrawLine(centerX, centerY - size * 0.3f, centerX, centerY - size * 0.3f + size * 0.38f * pop2);
                canvas.FillCircle(centerX, centerY + size * 0.24f, Math.Max(0.8f, size * 0.06f) * pop2);
                break;
        }
    }

    private static Color PanelColor(int pageIndex, int panelIndex) =>
        PanelColors[(pageIndex * 2 + panelIndex) % PanelColors.Length];

    private static RectF R(ComicRect rect) => new((float)rect.X, (float)rect.Y, (float)rect.Width, (float)rect.Height);

    private static PathF Triangle(float x1, float y1, float x2, float y2, float x3, float y3)
    {
        var path = new PathF(x1, y1);
        path.LineTo(x2, y2);
        path.LineTo(x3, y3);
        path.Close();
        return path;
    }
}
