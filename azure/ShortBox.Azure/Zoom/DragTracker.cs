namespace ShortBox.Azure.Zoom;

/// <summary>What <see cref="DragTracker.Move"/> made of a movement.</summary>
public enum DragStep
{
    /// <summary>Nothing for the owner to do: still under the slop, ignored, or not a horizontal drag.</summary>
    None,
    /// <summary>The finger has moved far enough, mostly sideways, to be a drag. <see cref="DragTracker.TravelX"/> is where it stands.</summary>
    Started,
    /// <summary>A drag already under way moved on.</summary>
    Moved,
}

/// <summary>
/// Tells a horizontal drag from a tap or a vertical drag, and follows it. Nothing happens until the finger has travelled the slop
/// distance; if that travel is mostly sideways it becomes a drag and everything since the touch counts towards
/// <see cref="TravelX"/> (so the page does not jump by the slop), otherwise the gesture is ignored until the next
/// <see cref="Begin"/>. Times are passed in so the velocity at release is testable.
/// </summary>
public sealed class DragTracker
{
    private enum Phase
    {
        /// <summary>No finger down, or the drag already finished.</summary>
        Idle,
        /// <summary>Finger down, not moved far enough to know what it is doing.</summary>
        Pending,
        Dragging,
        /// <summary>Not a horizontal drag, or cancelled: ignored until the next touch.</summary>
        Rejected,
    }

    /// <summary>Only movement in this long before release counts towards the release velocity.</summary>
    private const long VelocityWindowMs = 100;

    private readonly double _slop;
    private readonly List<(long Time, double Travel)> _samples = [];
    private Phase _phase;
    private double _sumX;
    private double _sumY;

    /// <param name="slop">Travel, in device-independent units, before the direction is decided.</param>
    public DragTracker(double slop = 8)
    {
        _slop = slop;
    }

    public bool IsDragging => _phase == Phase.Dragging;

    /// <summary>How far the finger has gone sideways since it went down (positive is to the right), once a drag has started.</summary>
    public double TravelX { get; private set; }

    /// <summary>A finger went down.</summary>
    public void Begin()
    {
        _phase = Phase.Pending;
        _sumX = 0;
        _sumY = 0;
        this.TravelX = 0;
        _samples.Clear();
    }

    /// <summary>The finger moved by (<paramref name="dx"/>, <paramref name="dy"/>) at <paramref name="timeMs"/>.</summary>
    public DragStep Move(double dx, double dy, long timeMs)
    {
        switch (_phase)
        {
            case Phase.Pending:
                _sumX += dx;
                _sumY += dy;
                if (Math.Sqrt(_sumX * _sumX + _sumY * _sumY) < _slop)
                {
                    return DragStep.None;
                }

                if (Math.Abs(_sumX) <= Math.Abs(_sumY))
                {
                    _phase = Phase.Rejected;
                    return DragStep.None;
                }

                _phase = Phase.Dragging;
                this.TravelX = _sumX;
                this.Sample(timeMs);
                return DragStep.Started;
            case Phase.Dragging:
                this.TravelX += dx;
                this.Sample(timeMs);
                return DragStep.Moved;
            default:
                return DragStep.None;
        }
    }

    /// <summary>
    /// The finger lifted. Returns true if a drag was under way, with how fast it was going sideways in units per second at the
    /// moment of release (zero if the finger had come to rest first).
    /// </summary>
    public bool End(long timeMs, out double velocityX)
    {
        var wasDragging = _phase == Phase.Dragging;
        velocityX = wasDragging ? this.Velocity(timeMs) : 0;
        _phase = Phase.Idle;
        return wasDragging;
    }

    /// <summary>Gives the gesture up (a second finger came down, say). Returns true if a drag was under way.</summary>
    public bool Cancel()
    {
        var wasDragging = _phase == Phase.Dragging;
        _phase = Phase.Rejected;
        return wasDragging;
    }

    private void Sample(long timeMs)
    {
        _samples.Add((timeMs, this.TravelX));
        while (_samples.Count > 1 && _samples[0].Time < timeMs - VelocityWindowMs)
        {
            _samples.RemoveAt(0);
        }
    }

    private double Velocity(long timeMs)
    {
        if (_samples.Count < 2 || timeMs - _samples[^1].Time > VelocityWindowMs)
        {
            return 0;
        }

        var first = _samples[0];
        var last = _samples[^1];
        var span = last.Time - first.Time;
        return span <= 0 ? 0 : (last.Travel - first.Travel) / span * 1000;
    }
}
