using ShortBox.Azure.Comic;

namespace ShortBoxMobile;

/// <summary>
/// A loading indicator that draws a little comic book, a page at a time: a pencil fills in the panels, a figure turns up with
/// a speech balloon, and the page turns. It animates only while <see cref="IsRunning"/> and attached to the screen, and
/// loops until then. What it shows and when is <see cref="ComicTimeline"/>; the painting is <see cref="ComicDrawable"/>.
/// </summary>
public class ComicLoadingView : GraphicsView
{
    private const string AnimationName = "ComicLoadingView.Loop";

    private readonly ComicDrawable _drawable = new();

    public ComicLoadingView()
    {
        this.Drawable = _drawable;
        this.WidthRequest = 116;
        this.HeightRequest = 137;
        this.InputTransparent = true;
    }

    public static readonly BindableProperty IsRunningProperty = BindableProperty.Create(
        nameof(IsRunning), typeof(bool), typeof(ComicLoadingView), false,
        propertyChanged: (view, _, _) => ((ComicLoadingView)view).Update());

    public bool IsRunning
    {
        get => (bool)GetValue(IsRunningProperty);
        set => SetValue(IsRunningProperty, value);
    }

    protected override void OnHandlerChanged()
    {
        base.OnHandlerChanged();
        this.Update();
    }

    private void Update()
    {
        if (this.IsRunning && this.Handler is not null)
        {
            this.Start();
        }
        else
        {
            this.AbortAnimation(AnimationName);
        }
    }

    private void Start()
    {
        if (this.AnimationIsRunning(AnimationName))
        {
            return;
        }

        var loop = ComicTimeline.LoopSeconds;
        var animation = new Animation(progress =>
        {
            _drawable.Seconds = progress * loop;
            this.Invalidate();
        });
        animation.Commit(this, AnimationName, 16, (uint)(loop * 1000), Easing.Linear, repeat: () => true);
    }
}
