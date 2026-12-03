using ShortBox.Azure.Zoom;

namespace ShortBox.Acquisition.Test;

[TestClass]
public class WideSpreadTests
{
    private const double Tolerance = 1e-6;
    private const double SpreadRatio = 3975.0 / 3056.0; // ~1.30 (typical 2-page comic spread)
    private const double SinglePageRatio = 1988.0 / 3056.0; // ~0.65 (typical single comic page)

    private static readonly ZoomSize PortraitPhone = new(400, 800);
    private static readonly ZoomSize PortraitTablet = new(800, 1200);
    private static readonly ZoomSize LandscapeMonitor = new(1600, 900);

    // --- detection ------------------------------------------------------------------------

    [TestMethod]
    public void DoublePageSpreadOnPortraitScreensIsDetected()
    {
        Assert.IsTrue(WideSpread.IsWideSpread(SpreadRatio, PortraitPhone));
        Assert.IsTrue(WideSpread.IsWideSpread(SpreadRatio, PortraitTablet));
    }

    [TestMethod]
    public void SinglePageIsNotASpreadOnAnyScreen()
    {
        Assert.IsFalse(WideSpread.IsWideSpread(SinglePageRatio, PortraitPhone));
        Assert.IsFalse(WideSpread.IsWideSpread(SinglePageRatio, PortraitTablet));
        Assert.IsFalse(WideSpread.IsWideSpread(SinglePageRatio, LandscapeMonitor));
    }

    [TestMethod]
    public void SpreadOnWideLandscapeMonitorDoesNotNeedAutoZoom()
    {
        // A 1.30 spread on a 1.78 monitor already fits full height with no horizontal clipping.
        Assert.IsFalse(WideSpread.IsWideSpread(SpreadRatio, LandscapeMonitor));
    }

    [TestMethod]
    public void GatefoldThreePageSpreadEvenTriggersOnLandscapeMonitor()
    {
        // A 2.4x foldout on a 1.78 monitor still has 1.35x aspect gain.
        Assert.IsTrue(WideSpread.IsWideSpread(2.4, LandscapeMonitor));
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow(0.0)]
    [DataRow(-1.5)]
    [DataRow(double.NaN)]
    [DataRow(double.PositiveInfinity)]
    public void InvalidOrMissingAspectRatioIsNeverASpread(double? ratio)
    {
        Assert.IsFalse(WideSpread.IsWideSpread(ratio, PortraitPhone));
    }

    [TestMethod]
    public void EmptyViewIsNeverASpread()
    {
        Assert.IsFalse(WideSpread.IsWideSpread(SpreadRatio, new ZoomSize(0, 800)));
        Assert.IsFalse(WideSpread.IsWideSpread(SpreadRatio, new ZoomSize(400, 0)));
    }

    // --- initial half ---------------------------------------------------------------------

    [TestMethod]
    public void EnteringForwardOpensLeftHalfAndEnteringBackwardOpensRightHalf()
    {
        Assert.AreEqual(WideSpread.LeftHalf, WideSpread.InitialHalf(enteredFromEnd: false));
        Assert.AreEqual(WideSpread.RightHalf, WideSpread.InitialHalf(enteredFromEnd: true));
    }

    // --- horizontal stepping --------------------------------------------------------------

    [TestMethod]
    public void SteppingForwardFromLeftHalfLandsOnRightHalfThenStopsAtEdge()
    {
        var geometry = new ZoomGeometry(PortraitPhone, SpreadRatio);
        var leftState = geometry.ZoomToRect(WideSpread.LeftHalf);
        var leftVisible = geometry.VisibleRect(leftState);

        Assert.IsTrue(WideSpread.TryStep(leftVisible, forward: true, out var rightTarget));
        Assert.AreEqual(0.5, rightTarget.X, Tolerance);
        Assert.AreEqual(0.5, rightTarget.Width, Tolerance);
        Assert.AreEqual(1.0, rightTarget.Right, Tolerance);

        var rightState = geometry.ZoomToRect(rightTarget);
        var rightVisible = geometry.VisibleRect(rightState);
        Assert.IsFalse(WideSpread.TryStep(rightVisible, forward: true, out _));
    }

    [TestMethod]
    public void SteppingBackwardFromRightHalfLandsOnLeftHalfThenStopsAtEdge()
    {
        var geometry = new ZoomGeometry(PortraitPhone, SpreadRatio);
        var rightState = geometry.ZoomToRect(WideSpread.RightHalf);
        var rightVisible = geometry.VisibleRect(rightState);

        Assert.IsTrue(WideSpread.TryStep(rightVisible, forward: false, out var leftTarget));
        Assert.AreEqual(0.0, leftTarget.X, Tolerance);
        Assert.AreEqual(0.5, leftTarget.Width, Tolerance);

        var leftState = geometry.ZoomToRect(leftTarget);
        var leftVisible = geometry.VisibleRect(leftState);
        Assert.IsFalse(WideSpread.TryStep(leftVisible, forward: false, out _));
    }

    [TestMethod]
    public void SteppingAcrossSlightlyWiderHalfOnTabletCompletesInOneStep()
    {
        var geometry = new ZoomGeometry(PortraitTablet, SpreadRatio);
        var leftVisible = geometry.VisibleRect(geometry.ZoomToRect(WideSpread.LeftHalf));
        Assert.IsTrue(leftVisible.Width > 0.5 && leftVisible.Width < 0.7);

        Assert.IsTrue(WideSpread.TryStep(leftVisible, forward: true, out var rightTarget));
        Assert.AreEqual(1.0, rightTarget.Right, Tolerance);
        Assert.AreEqual(leftVisible.Width, rightTarget.Width, Tolerance);

        var rightVisible = geometry.VisibleRect(geometry.ZoomToRect(rightTarget));
        Assert.IsFalse(WideSpread.TryStep(rightVisible, forward: true, out _));
    }

    [TestMethod]
    public void SteppingAcrossDeepZoomWalksCleanlyAndSnapsToEdgeWithoutTinyRemainder()
    {
        var current = new ZoomRect(0, 0.25, 0.25, 0.5);
        var steps = 0;
        while (WideSpread.TryStep(current, forward: true, out var next))
        {
            Assert.IsTrue(next.X > current.X);
            Assert.AreEqual(current.Y, next.Y, Tolerance);
            Assert.AreEqual(current.Height, next.Height, Tolerance);
            current = next;
            steps++;
            Assert.IsTrue(steps <= 6, "Should reach the edge in a handful of steps");
        }

        Assert.AreEqual(1.0, current.Right, Tolerance);
        Assert.AreEqual(3, steps);
    }

    [TestMethod]
    public void FullWidthPageNeverStepsHorizontally()
    {
        var full = new ZoomRect(0, 0, 1, 1);
        Assert.IsFalse(WideSpread.TryStep(full, forward: true, out _));
        Assert.IsFalse(WideSpread.TryStep(full, forward: false, out _));
    }

    // --- indicators -----------------------------------------------------------------------

    [TestMethod]
    public void FullPageHidesIndicators()
    {
        var state = WideSpread.IndicatorFor(new ZoomRect(0, 0, 1, 1));
        Assert.IsFalse(state.IsHorizontallyZoomed);
        Assert.IsFalse(state.HasOffscreenLeft);
        Assert.IsFalse(state.HasOffscreenRight);
    }

    [TestMethod]
    public void LeftHalfShowsRightEdgeHintOnly()
    {
        var state = WideSpread.IndicatorFor(new ZoomRect(0, 0, 0.5, 1));
        Assert.IsTrue(state.IsHorizontallyZoomed);
        Assert.IsFalse(state.HasOffscreenLeft);
        Assert.IsTrue(state.HasOffscreenRight);
        Assert.AreEqual(0.0, state.ThumbStart, Tolerance);
        Assert.AreEqual(0.5, state.ThumbWidth, Tolerance);
    }

    [TestMethod]
    public void MiddleOfSpreadShowsBothEdgeHints()
    {
        var state = WideSpread.IndicatorFor(new ZoomRect(0.25, 0, 0.5, 1));
        Assert.IsTrue(state.IsHorizontallyZoomed);
        Assert.IsTrue(state.HasOffscreenLeft);
        Assert.IsTrue(state.HasOffscreenRight);
        Assert.AreEqual(0.25, state.ThumbStart, Tolerance);
        Assert.AreEqual(0.5, state.ThumbWidth, Tolerance);
    }

    [TestMethod]
    public void RightHalfShowsLeftEdgeHintOnly()
    {
        var state = WideSpread.IndicatorFor(new ZoomRect(0.5, 0, 0.5, 1));
        Assert.IsTrue(state.IsHorizontallyZoomed);
        Assert.IsTrue(state.HasOffscreenLeft);
        Assert.IsFalse(state.HasOffscreenRight);
        Assert.AreEqual(0.5, state.ThumbStart, Tolerance);
        Assert.AreEqual(0.5, state.ThumbWidth, Tolerance);
    }
}
