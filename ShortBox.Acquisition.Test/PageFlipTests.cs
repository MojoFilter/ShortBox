using ShortBox.Azure;

namespace ShortBox.Acquisition.Test;

[TestClass]
public class PageFlipTests
{
    [TestMethod]
    public void APageAtRestIsFlatAndTheOnesAfterItAreToo()
    {
        Assert.AreEqual(0, PageFlip.RotationY(3, 3));
        Assert.AreEqual(0, PageFlip.RotationY(4, 3));
        Assert.AreEqual(0, PageFlip.RotationY(9, 3));
    }

    [TestMethod]
    public void PagesBeforeThePositionHaveSwungAllTheWayOver()
    {
        Assert.AreEqual(-180, PageFlip.RotationY(2, 3));
        Assert.AreEqual(-180, PageFlip.RotationY(0, 3));
    }

    [TestMethod]
    public void ThePageBeingTurnedSwingsInProportionToThePosition()
    {
        Assert.AreEqual(-72, PageFlip.RotationY(3, 3.4), 1e-9);
        Assert.AreEqual(-90, PageFlip.RotationY(3, 3.5), 1e-9);
    }

    [TestMethod]
    public void ThePageTurningBackSwingsTheOtherWay()
    {
        // Dragging back from page 3 to page 2: page 2 comes back over, from -180 towards 0, 40% of the way at position 2.6.
        Assert.AreEqual(-108, PageFlip.RotationY(2, 2.6), 1e-9);
        Assert.AreEqual(-36, PageFlip.RotationY(2, 2.2), 1e-9);
    }

    [TestMethod]
    public void ThePageTurningDarkensAsItGoes()
    {
        Assert.AreEqual(0, PageFlip.Shade(3, 3), 1e-9);
        Assert.IsTrue(PageFlip.Shade(3, 3.5) > PageFlip.Shade(3, 3.2));
        Assert.AreEqual(PageFlip.TurnedShade, PageFlip.Shade(3, 4), 1e-9);
    }

    [TestMethod]
    public void ThePageUnderTheTurningOneIsInShadowUntilItIsUncovered()
    {
        Assert.AreEqual(PageFlip.UncoveredShade, PageFlip.Shade(4, 3), 1e-9, "fully covered by page 3 about to turn");
        Assert.IsTrue(PageFlip.Shade(4, 3.8) < PageFlip.Shade(4, 3.2));
        Assert.AreEqual(0, PageFlip.Shade(4, 4), 1e-9, "page 3 has gone, page 4 is at rest");
    }

    [TestMethod]
    public void TheFirstPageHasNothingToBeUncoveredBy()
    {
        Assert.AreEqual(0, PageFlip.Shade(0, 0), 1e-9);
    }

    [TestMethod]
    public void TheCentrePageIsTheNearestWholePage()
    {
        Assert.AreEqual(3, PageFlip.Centre(3.0));
        Assert.AreEqual(3, PageFlip.Centre(3.4));
        Assert.AreEqual(4, PageFlip.Centre(3.5));
        Assert.AreEqual(4, PageFlip.Centre(3.9));
    }

    [TestMethod]
    public void AnyPositionOnlyNeedsThePagesEitherSideOfTheCentre()
    {
        for (var position = 0.0; position <= 10; position += 0.05)
        {
            var centre = PageFlip.Centre(position);
            Assert.IsTrue(Math.Floor(position) >= centre - 1, $"floor at {position}");
            Assert.IsTrue(Math.Ceiling(position) <= centre + 1, $"ceiling at {position}");
        }
    }

    [TestMethod]
    public void DraggingLeftAcrossTheWholeViewTurnsOnePage()
    {
        Assert.AreEqual(4, PageFlip.PositionAfterDrag(3, -800, 800, 10), 1e-9);
        Assert.AreEqual(3.25, PageFlip.PositionAfterDrag(3, -200, 800, 10), 1e-9);
        Assert.AreEqual(2.5, PageFlip.PositionAfterDrag(3, 400, 800, 10), 1e-9);
    }

    [TestMethod]
    public void DraggingCannotGoPastEitherEndOfTheBook()
    {
        Assert.AreEqual(0, PageFlip.PositionAfterDrag(0, 500, 800, 10));
        Assert.AreEqual(9, PageFlip.PositionAfterDrag(9, -500, 800, 10));
    }

    [TestMethod]
    public void AViewWithNoWidthDoesNotMove()
    {
        Assert.AreEqual(3, PageFlip.PositionAfterDrag(3, -100, 0, 10));
    }

    [TestMethod]
    public void AFingerMovingLeftIsGoingForward()
    {
        Assert.AreEqual(2.5, PageFlip.Velocity(-2000, 800), 1e-9);
        Assert.AreEqual(-1, PageFlip.Velocity(800, 800), 1e-9);
        Assert.AreEqual(0, PageFlip.Velocity(-2000, 0));
    }

    [TestMethod]
    public void ASlowReleaseGoesToTheNearerPage()
    {
        Assert.AreEqual(3, PageFlip.Settle(3.4, 0, 10));
        Assert.AreEqual(4, PageFlip.Settle(3.6, 0.2, 10));
        Assert.AreEqual(3, PageFlip.Settle(2.6, -0.2, 10), "dragged back from page 3 less than halfway: springs back");
        Assert.AreEqual(2, PageFlip.Settle(2.4, 0, 10), "dragged back from page 3 more than halfway: goes to page 2");
    }

    [TestMethod]
    public void AFlickGoesTheWayItWasFlickedEvenFromAShortDrag()
    {
        Assert.AreEqual(4, PageFlip.Settle(3.1, 2.5, 10));
        Assert.AreEqual(2, PageFlip.Settle(2.9, -2.5, 10));
    }

    [TestMethod]
    public void NeverSettlesPastTheEndsOfTheBook()
    {
        Assert.AreEqual(9, PageFlip.Settle(9, 3, 10));
        Assert.AreEqual(0, PageFlip.Settle(0, -3, 10));
        Assert.AreEqual(0, PageFlip.Settle(0, 3, 1));
    }

    [TestMethod]
    public void ARestAtAWholePageStaysPut()
    {
        Assert.AreEqual(5, PageFlip.Settle(5, 0, 10));
    }

    [TestMethod]
    public void ATurnTakesLongerTheFartherItGoesButNeverVeryLong()
    {
        Assert.AreEqual(360, PageFlip.DurationMs(1));
        Assert.AreEqual(240, PageFlip.DurationMs(0.5));
        Assert.AreEqual(120, PageFlip.DurationMs(0));
        Assert.AreEqual(360, PageFlip.DurationMs(5));
    }
}
