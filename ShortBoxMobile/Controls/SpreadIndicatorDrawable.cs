using Microsoft.Maui.Graphics;
using ShortBox.Azure.Zoom;

namespace ShortBoxMobile;

/// <summary>
/// Paints subtle, non-interactive visual cues over a zoomed page: a slim horizontal position bar along the bottom edge and
/// translucent chevron pills along whichever side edges still have off-screen artwork.
/// </summary>
internal sealed class SpreadIndicatorDrawable : IDrawable
{
    private static readonly Color TrackFill = Color.FromRgba(0, 0, 0, 128);
    private static readonly Color TrackStroke = Color.FromRgba(255, 255, 255, 64);
    private static readonly Color ThumbFill = Color.FromRgba(255, 240, 214, 224);
    private static readonly Color PillFill = Color.FromRgba(0, 0, 0, 118);
    private static readonly Color PillStroke = Color.FromRgba(255, 255, 255, 68);
    private static readonly Color ChevronColor = Color.FromRgba(255, 240, 214, 232);

    private SpreadIndicatorState _state = SpreadIndicatorState.Hidden;
    private bool _showBar;
    private bool _showArrows;

    public bool HasVisibleContent =>
        _state.IsHorizontallyZoomed
        && (_showBar || (_showArrows && (_state.HasOffscreenLeft || _state.HasOffscreenRight)));

    public void Update(SpreadIndicatorState state, bool showBar, bool showArrows)
    {
        _state = state;
        _showBar = showBar;
        _showArrows = showArrows;
    }

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        if (!this.HasVisibleContent || dirtyRect.Width <= 0 || dirtyRect.Height <= 0)
        {
            return;
        }

        canvas.SaveState();
        canvas.Antialias = true;

        if (_showBar)
        {
            DrawPositionBar(canvas, dirtyRect, _state);
        }

        if (_showArrows)
        {
            if (_state.HasOffscreenLeft)
            {
                DrawEdgeChevron(canvas, dirtyRect, isRight: false);
            }

            if (_state.HasOffscreenRight)
            {
                DrawEdgeChevron(canvas, dirtyRect, isRight: true);
            }
        }

        canvas.RestoreState();
    }

    private static void DrawPositionBar(ICanvas canvas, RectF bounds, SpreadIndicatorState state)
    {
        var trackWidth = MathF.Min(bounds.Width * 0.45f, 180f);
        if (trackWidth < 40f)
        {
            return;
        }

        const float trackHeight = 6f;
        const float bottomMargin = 14f;
        var trackX = bounds.X + (bounds.Width - trackWidth) / 2f;
        var trackY = bounds.Bottom - bottomMargin - trackHeight;
        var radius = trackHeight / 2f;

        canvas.FillColor = TrackFill;
        canvas.FillRoundedRectangle(trackX, trackY, trackWidth, trackHeight, radius);

        canvas.StrokeColor = TrackStroke;
        canvas.StrokeSize = 1f;
        canvas.DrawRoundedRectangle(trackX, trackY, trackWidth, trackHeight, radius);

        var thumbWidth = MathF.Max((float)state.ThumbWidth * trackWidth, 14f);
        thumbWidth = MathF.Min(thumbWidth, trackWidth);
        var maxOffset = trackWidth - thumbWidth;
        var thumbX = trackX + Math.Clamp((float)state.ThumbStart * trackWidth, 0f, maxOffset);

        canvas.FillColor = ThumbFill;
        canvas.FillRoundedRectangle(thumbX, trackY + 0.5f, thumbWidth, trackHeight - 1f, radius);
    }

    private static void DrawEdgeChevron(ICanvas canvas, RectF bounds, bool isRight)
    {
        const float pillWidth = 22f;
        const float pillHeight = 42f;
        const float sideMargin = 8f;
        const float cornerRadius = 11f;

        var x = isRight
            ? bounds.Right - sideMargin - pillWidth
            : bounds.X + sideMargin;
        var y = bounds.Y + (bounds.Height - pillHeight) / 2f;

        canvas.FillColor = PillFill;
        canvas.FillRoundedRectangle(x, y, pillWidth, pillHeight, cornerRadius);

        canvas.StrokeColor = PillStroke;
        canvas.StrokeSize = 1f;
        canvas.DrawRoundedRectangle(x, y, pillWidth, pillHeight, cornerRadius);

        var cx = x + pillWidth / 2f;
        var cy = y + pillHeight / 2f;
        const float halfH = 6f;
        const float halfW = 3.5f;

        canvas.StrokeColor = ChevronColor;
        canvas.StrokeSize = 2f;
        canvas.StrokeLineCap = LineCap.Round;
        canvas.StrokeLineJoin = LineJoin.Round;

        var path = new PathF();
        if (isRight)
        {
            path.MoveTo(cx - halfW, cy - halfH);
            path.LineTo(cx + halfW, cy);
            path.LineTo(cx - halfW, cy + halfH);
        }
        else
        {
            path.MoveTo(cx + halfW, cy - halfH);
            path.LineTo(cx - halfW, cy);
            path.LineTo(cx + halfW, cy + halfH);
        }

        canvas.DrawPath(path);
    }
}
