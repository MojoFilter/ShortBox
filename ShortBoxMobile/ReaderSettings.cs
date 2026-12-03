using ShortBox.Azure.Zoom;

namespace ShortBoxMobile;

/// <summary>How the reader moves from one page to the next.</summary>
public enum PageTurnStyle
{
    /// <summary>Pages glide sideways. A tap, button or key animates it, and a swipe follows the finger.</summary>
    Slide,
    /// <summary>The page swings over from its left edge like a page in a book, following the finger when dragged.</summary>
    Flip,
    /// <summary>A tap, button or key jumps straight to the next page. A swipe still slides with the finger.</summary>
    Instant,
}

/// <summary>How the reader behaves, kept across launches in the app's preferences.</summary>
public sealed class ReaderSettings : ObservableObject
{
    private const string PageTurnKey = "reader.pageTurnStyle";
    private const string AutoZoomWideSpreadsKey = "reader.autoZoomWideSpreads";
    private const string PreviewFullSpreadFirstKey = "reader.previewFullSpreadFirst";
    private const string ShowZoomPositionBarKey = "reader.showZoomPositionBar";
    private const string ShowZoomEdgeHintsKey = "reader.showZoomEdgeHints";
    private const string PanBeforeTurningPageKey = "reader.panBeforeTurningPage";

    /// <summary>The older on/off setting, read only when there is no page turn style yet so that people keep what they chose.</summary>
    private const string LegacyAnimatePageTurnsKey = "reader.animatePageTurns";

    /// <summary>How the reader turns the page. Read when the reader opens.</summary>
    public PageTurnStyle PageTurn
    {
        get
        {
            if (Preferences.Default.ContainsKey(PageTurnKey))
            {
                var stored = Preferences.Default.Get(PageTurnKey, (int)PageTurnStyle.Slide);
                return Enum.IsDefined(typeof(PageTurnStyle), stored) ? (PageTurnStyle)stored : PageTurnStyle.Slide;
            }

            return Preferences.Default.Get(LegacyAnimatePageTurnsKey, true) ? PageTurnStyle.Slide : PageTurnStyle.Instant;
        }
        set
        {
            if (value != this.PageTurn)
            {
                Preferences.Default.Set(PageTurnKey, (int)value);
                this.OnPropertyChanged();
                this.OnPropertyChanged(nameof(PageTurnIndex));
            }
        }
    }

    /// <summary>The same choice as a position in the settings picker (in the order of <see cref="PageTurnStyle"/>).</summary>
    public int PageTurnIndex
    {
        get => (int)this.PageTurn;
        set
        {
            // A picker reports -1 when it is cleared, which is not a choice.
            if (Enum.IsDefined(typeof(PageTurnStyle), value))
            {
                this.PageTurn = (PageTurnStyle)value;
            }
        }
    }

    /// <summary>Automatically zooms wide double-page spreads to one half at a time on narrower screens.</summary>
    public bool AutoZoomWideSpreads
    {
        get => Preferences.Default.Get(AutoZoomWideSpreadsKey, true);
        set => this.SetBool(AutoZoomWideSpreadsKey, value, this.AutoZoomWideSpreads);
    }

    /// <summary>When auto-zooming a wide spread, show the whole spread briefly before gliding into the first half.</summary>
    public bool PreviewFullSpreadFirst
    {
        get => Preferences.Default.Get(PreviewFullSpreadFirstKey, true);
        set => this.SetBool(PreviewFullSpreadFirstKey, value, this.PreviewFullSpreadFirst);
    }

    /// <summary>Shows a slim horizontal position bar at the bottom edge whenever part of the page is off-screen.</summary>
    public bool ShowZoomPositionBar
    {
        get => Preferences.Default.Get(ShowZoomPositionBarKey, true);
        set => this.SetBool(ShowZoomPositionBarKey, value, this.ShowZoomPositionBar);
    }

    /// <summary>Shows subtle arrows on the left or right edge when more of the page extends off-screen that way.</summary>
    public bool ShowZoomEdgeHints
    {
        get => Preferences.Default.Get(ShowZoomEdgeHintsKey, true);
        set => this.SetBool(ShowZoomEdgeHintsKey, value, this.ShowZoomEdgeHints);
    }

    /// <summary>When zoomed horizontally, edge taps and navigation keys pan across the spread before turning to the next page.</summary>
    public bool PanBeforeTurningPage
    {
        get => Preferences.Default.Get(PanBeforeTurningPageKey, true);
        set => this.SetBool(PanBeforeTurningPageKey, value, this.PanBeforeTurningPage);
    }

    /// <summary>Captures the current spread and zoom options for a reader session.</summary>
    public SpreadOptions GetSpreadOptions() => new(
        AutoZoomWideSpreads: this.AutoZoomWideSpreads,
        PreviewFullSpreadFirst: this.PreviewFullSpreadFirst,
        ShowPositionBar: this.ShowZoomPositionBar,
        ShowEdgeHints: this.ShowZoomEdgeHints,
        PanBeforeTurningPage: this.PanBeforeTurningPage);

    private void SetBool(string key, bool value, bool current, [System.Runtime.CompilerServices.CallerMemberName] string propertyName = null)
    {
        if (value != current)
        {
            Preferences.Default.Set(key, value);
            this.OnPropertyChanged(propertyName);
        }
    }
}
