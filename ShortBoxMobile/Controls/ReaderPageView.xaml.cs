using ShortBox.Azure.Zoom;

namespace ShortBoxMobile;

/// <summary>
/// One page in the pager: a <see cref="ZoomPanView"/> around the image, an optional overlay of horizontal zoom indicators
/// (position bar and edge arrows), and a <see cref="LoadStateView"/> for that page's own loading and error state, bound to a
/// <see cref="ReaderPage"/>. A pager recycles these views between pages, so the zoom is put back to fitted whenever the page
/// or its image changes, and never carries over to another page.
/// </summary>
public partial class ReaderPageView : ContentView
{
    private static readonly TimeSpan SpreadPreviewDelay = TimeSpan.FromMilliseconds(380);
    private static readonly TimeSpan LeaveResetDelay = TimeSpan.FromMilliseconds(450);

    private readonly SpreadIndicatorDrawable _indicator = new();
    private ReaderPage _page;
    private bool _autoZoomedThisVisit;
    private int _autoZoomGeneration;
    private int _resetGeneration;

    public ReaderPageView()
    {
        InitializeComponent();
        this.spreadIndicator.Drawable = _indicator;
        this.zoomView.SizeChanged += this.OnZoomSizeChanged;
    }

    /// <summary>A tap on the page, in this view's coordinates, once it is clear it is not a double tap.</summary>
    public event EventHandler<ZoomTappedEventArgs> Tapped;

    /// <summary>A navigation key (Windows) asked to move to the previous or next page. Swipes are the pager's.</summary>
    public event EventHandler<ZoomNavigationEventArgs> NavigationRequested;

    /// <summary>A horizontal drag across the page, for a pager that follows the finger. Only raised once <see cref="IsDragNavigationEnabled"/> is on.</summary>
    public event EventHandler<ZoomDragEventArgs> Dragged;

    /// <summary>Whether a drag across this page (not zoomed, or at a horizontal edge) is raised as <see cref="Dragged"/>.</summary>
    public bool IsDragNavigationEnabled
    {
        get => this.zoomView.IsDragNavigationEnabled;
        set => this.zoomView.IsDragNavigationEnabled = value;
    }

    /// <summary>
    /// When the pan-before-turning option is enabled and this page has off-screen content in the requested direction, glides
    /// smoothly to the next horizontal slice and returns true. Returns false when the caller should turn the page instead.
    /// </summary>
    public bool TryStepSpread(bool forward)
    {
        if (_page is not { Spread.PanBeforeTurningPage: true })
        {
            return false;
        }

        this.CancelAutoZoom();
        return this.zoomView.TryStepHorizontal(forward);
    }

    protected override void OnBindingContextChanged()
    {
        base.OnBindingContextChanged();
        if (_page is not null)
        {
            _page.PropertyChanged -= this.OnPagePropertyChanged;
        }

        _page = this.BindingContext as ReaderPage;
        if (_page is not null)
        {
            _page.PropertyChanged += this.OnPagePropertyChanged;
        }

        this.CancelAutoZoom();
        this.CancelPendingReset();
        _autoZoomedThisVisit = false;
        _ = this.zoomView.Reset(animated: false);
        this.RefreshIndicator(this.zoomView.VisibleZoomRect);
        this.TryScheduleAutoZoom();
    }

    private void OnPagePropertyChanged(object sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(ReaderPage.Source):
                this.CancelAutoZoom();
                this.CancelPendingReset();
                _autoZoomedThisVisit = false;
                _ = this.zoomView.Reset(animated: false);
                this.RefreshIndicator(this.zoomView.VisibleZoomRect);
                this.TryScheduleAutoZoom();
                break;
            case nameof(ReaderPage.IsCurrent):
                if (_page is { IsCurrent: true })
                {
                    this.CancelPendingReset();
                    this.RefreshIndicator(this.zoomView.VisibleZoomRect);
                    this.TryScheduleAutoZoom();
                }
                else
                {
                    this.CancelAutoZoom();
                    _autoZoomedThisVisit = false;
                    this.RefreshIndicator(this.zoomView.VisibleZoomRect);
                    this.ScheduleLeaveReset();
                }

                break;
        }
    }

    private void OnZoomSizeChanged(object sender, EventArgs e)
    {
        this.RefreshIndicator(this.zoomView.VisibleZoomRect);
        this.TryScheduleAutoZoom();
    }

    private void OnViewportChanged(object sender, ZoomRect visible) => this.RefreshIndicator(visible);

    private void OnUserInteractionStarted(object sender, EventArgs e) => this.CancelAutoZoom();

    private void OnZoomTapped(object sender, ZoomTappedEventArgs e) => this.Tapped?.Invoke(this, e);

    private void OnZoomDragged(object sender, ZoomDragEventArgs e) => this.Dragged?.Invoke(this, e);

    private void OnZoomNavigationRequested(object sender, ZoomNavigationEventArgs e)
    {
        if (this.TryStepSpread(forward: e.Direction == ZoomNavigation.Next))
        {
            return;
        }

        this.NavigationRequested?.Invoke(this, e);
    }

    private void TryScheduleAutoZoom()
    {
        if (_autoZoomedThisVisit
            || _page is not { IsCurrent: true, Source: not null, AspectRatio: { } ratio } page
            || !page.Spread.AutoZoomWideSpreads
            || this.zoomView.Width <= 0
            || this.zoomView.Height <= 0
            || !WideSpread.IsWideSpread(ratio, new ZoomSize(this.zoomView.Width, this.zoomView.Height)))
        {
            return;
        }

        _autoZoomedThisVisit = true;
        var generation = ++_autoZoomGeneration;
        if (!page.Spread.PreviewFullSpreadFirst)
        {
            _ = this.zoomView.ZoomToHalf(page.EnteredFromEnd, animated: false);
            return;
        }

        if (this.zoomView.IsZoomed)
        {
            _ = this.zoomView.Reset(animated: false);
        }

        // Land on the whole spread briefly so the full composition registers before gliding into the first half.
        this.Dispatcher.DispatchDelayed(SpreadPreviewDelay, () =>
        {
            if (generation != _autoZoomGeneration || !ReferenceEquals(_page, page) || !page.IsCurrent)
            {
                return;
            }

            _ = this.zoomView.ZoomToHalf(page.EnteredFromEnd, animated: true);
        });
    }

    private void ScheduleLeaveReset()
    {
        var generation = ++_resetGeneration;
        this.Dispatcher.DispatchDelayed(LeaveResetDelay, () =>
        {
            if (generation == _resetGeneration && _page is not { IsCurrent: true })
            {
                _ = this.zoomView.Reset(animated: false);
            }
        });
    }

    private void RefreshIndicator(ZoomRect visible)
    {
        if (_page is not { IsCurrent: true, Source: not null } page)
        {
            _indicator.Update(SpreadIndicatorState.Hidden, showBar: false, showArrows: false);
            this.spreadIndicator.IsVisible = false;
            return;
        }

        var state = WideSpread.IndicatorFor(visible);
        _indicator.Update(state, page.Spread.ShowPositionBar, page.Spread.ShowEdgeHints);
        var visibleNow = _indicator.HasVisibleContent;
        this.spreadIndicator.IsVisible = visibleNow;
        if (visibleNow)
        {
            this.spreadIndicator.Invalidate();
        }
    }

    private void CancelAutoZoom() => _autoZoomGeneration++;

    private void CancelPendingReset() => _resetGeneration++;
}
