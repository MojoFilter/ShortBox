using ShortBox.Azure;

namespace ShortBoxMobile;

/// <summary>
/// A pager that turns pages like a book: the page on top hinges on its left edge and swings over onto the next, darkening as it
/// goes and casting shade on the page it uncovers. It follows the finger while a page is dragged, and a tap, button or key runs
/// the same motion to the next page. The rules are in <see cref="PageFlip"/>; this keeps three <see cref="ReaderPageView"/>s
/// (the page, and one either side, page <c>k</c> always in view <c>k % 3</c> so turning a page only rebinds one of them) and
/// moves them by one number, the position.
/// </summary>
/// <remarks>
/// Only the page on top takes touches, and a zoomed page only pans, so a drag turns the page only from a fitted page.
/// <see cref="Position"/> is the page the pager is on or turning to, and changes at the moment a turn is decided, not when it
/// ends. It is raised as <see cref="PositionChanged"/> only for turns the reader made, never for <see cref="GoTo"/>.
/// </remarks>
public class FlipPager : Grid
{
    private const string AnimationName = "FlipPager.Turn";

    /// <summary>How far the camera sits from a turning page, in widths of the page. Further is flatter.</summary>
    private const double CameraDistanceInWidths = 3.5;

    private readonly Slot[] _slots = new Slot[3];
    private double _position;
    private int _committed;
    private double _dragOrigin;
    private bool _dragging;

    public FlipPager()
    {
        for (var i = 0; i < _slots.Length; i++)
        {
            _slots[i] = this.CreateSlot();
        }

        this.IsClippedToBounds = true;
        this.SizeChanged += (_, _) => this.Apply();
    }

    public static readonly BindableProperty PagesProperty = BindableProperty.Create(
        nameof(Pages),
        typeof(IReadOnlyList<ReaderPage>),
        typeof(FlipPager),
        null,
        propertyChanged: (pager, _, _) => ((FlipPager)pager).OnPagesChanged());

    /// <summary>Every page of the book. Each decides for itself whether to hold an image.</summary>
    public IReadOnlyList<ReaderPage> Pages
    {
        get => (IReadOnlyList<ReaderPage>)GetValue(PagesProperty);
        set => SetValue(PagesProperty, value);
    }

    /// <summary>The page the pager is on, or turning to.</summary>
    public int Position => _committed;

    /// <summary>The reader turned to a page by dragging. Not raised for <see cref="GoTo"/>.</summary>
    public event EventHandler<int> PositionChanged;

    /// <summary>A tap on the page on top, in that page's coordinates (the sender is the page view).</summary>
    public event EventHandler<ZoomTappedEventArgs> PageTapped;

    /// <summary>A navigation key (Windows) asked for the previous or next page.</summary>
    public event EventHandler<ZoomNavigationEventArgs> NavigationRequested;

    /// <summary>Moves to <paramref name="page"/>, turning pages on the way when <paramref name="animate"/>. A turn in progress carries on from where it is.</summary>
    public void GoTo(int page, bool animate)
    {
        var count = this.Pages?.Count ?? 0;
        if (count == 0)
        {
            return;
        }

        page = Math.Clamp(page, 0, count - 1);
        this.CancelTurn();
        _dragging = false;
        _committed = page;
        if (!animate || this.Width <= 0 || Math.Abs(_position - page) < 0.001)
        {
            _position = page;
            this.Apply();
            return;
        }

        this.AnimateTo(page, Easing.CubicInOut);
    }

    private Slot CreateSlot()
    {
        var view = new ReaderPageView { IsDragNavigationEnabled = true };
        view.Tapped += (sender, e) => this.PageTapped?.Invoke(sender, e);
        view.NavigationRequested += (_, e) => this.NavigationRequested?.Invoke(this, e);
        view.Dragged += this.OnDragged;

        var shade = new BoxView { Color = Colors.Black, BackgroundColor = Colors.Transparent, Opacity = 0, InputTransparent = true };
        var root = new Grid { AnchorX = 0, AnchorY = 0.5, IsVisible = false };
        root.Add(view);
        root.Add(shade);
        this.Add(root);
        return new Slot(root, view, shade);
    }

    private void OnPagesChanged()
    {
        this.CancelTurn();
        _dragging = false;
        foreach (var slot in _slots)
        {
            slot.Page = -1;
            slot.View.BindingContext = null;
        }

        _position = 0;
        _committed = 0;
        this.Apply();
    }

    private void OnDragged(object sender, ZoomDragEventArgs e)
    {
        var count = this.Pages?.Count ?? 0;
        if (count == 0)
        {
            return;
        }

        switch (e.Phase)
        {
            case ZoomDragPhase.Started:
                this.CancelTurn();
                _dragging = true;
                _dragOrigin = _position;
                this.Follow(e.TravelX, count);
                break;
            case ZoomDragPhase.Moved when _dragging:
                this.Follow(e.TravelX, count);
                break;
            case ZoomDragPhase.Completed when _dragging:
                _dragging = false;
                var pagesPerSecond = PageFlip.Velocity(e.VelocityX, this.Width);
                this.Decide(PageFlip.Settle(_position, pagesPerSecond, count), Easing.CubicOut);
                break;
            case ZoomDragPhase.Cancelled when _dragging:
                // A second finger came down: back to the page we were on.
                _dragging = false;
                this.Decide(_committed, Easing.CubicOut);
                break;
        }
    }

    private void Follow(double travelX, int count)
    {
        _position = PageFlip.PositionAfterDrag(_dragOrigin, travelX, this.Width, count);
        this.Apply();
    }

    /// <summary>The reader has chosen a page by lifting their finger: tell the owner now, and finish the turn.</summary>
    private void Decide(int page, Easing easing)
    {
        var changed = page != _committed;
        _committed = page;
        this.AnimateTo(page, easing);
        if (changed)
        {
            this.PositionChanged?.Invoke(this, page);
        }
    }

    private void AnimateTo(int page, Easing easing)
    {
        this.CancelTurn();
        var from = _position;
        var animation = new Animation(position =>
        {
            _position = position;
            this.Apply();
        }, from, page, easing);
        animation.Commit(
            this,
            AnimationName,
            16,
            (uint)PageFlip.DurationMs(page - from),
            finished: (_, cancelled) =>
            {
                if (!cancelled)
                {
                    _position = page;
                    this.Apply();
                }
            });
    }

    private void CancelTurn() => this.AbortAnimation(AnimationName);

    /// <summary>Puts every page where the position says it is.</summary>
    private void Apply()
    {
        var pages = this.Pages;
        var count = pages?.Count ?? 0;
        var centre = PageFlip.Centre(_position);
        for (var page = centre - 1; page <= centre + 1; page++)
        {
            var slot = _slots[((page % _slots.Length) + _slots.Length) % _slots.Length];
            var wanted = page >= 0 && page < count ? page : -1;
            if (slot.Page != wanted)
            {
                slot.Page = wanted;
                slot.View.BindingContext = wanted >= 0 ? pages[wanted] : null;
            }
        }

        foreach (var slot in _slots)
        {
            if (slot.Page < 0)
            {
                slot.Root.IsVisible = false;
                continue;
            }

            slot.Root.IsVisible = true;
            slot.Root.ZIndex = -slot.Page;
            slot.Root.InputTransparent = slot.Page != _committed;
            slot.Root.RotationY = PageFlip.RotationY(slot.Page, _position);
            slot.Shade.Opacity = PageFlip.Shade(slot.Page, _position);
            this.ApplyPerspective(slot.Root);
        }
    }

    /// <summary>
    /// Android's default camera sits close to the view, which is wrong for a page as big as the screen (the free edge swings
    /// past the camera). Move it back, in pixels, after the rotation is set.
    /// </summary>
    private void ApplyPerspective(VisualElement element)
    {
#if ANDROID
        if (element.Handler?.PlatformView is Android.Views.View native && this.Width > 0)
        {
            var density = native.Resources?.DisplayMetrics?.Density ?? 1f;
            native.SetCameraDistance((float)(this.Width * density * CameraDistanceInWidths));
        }
#endif
    }

    private sealed class Slot(Grid root, ReaderPageView view, BoxView shade)
    {
        public Grid Root { get; } = root;

        public ReaderPageView View { get; } = view;

        public BoxView Shade { get; } = shade;

        /// <summary>The page this slot holds, or -1.</summary>
        public int Page { get; set; } = -1;
    }
}
