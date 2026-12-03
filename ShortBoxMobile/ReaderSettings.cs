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
}
