using ShortBox.Azure.Zoom;

namespace ShortBox.Acquisition.Test;

[TestClass]
public class DragTrackerTests
{
    private readonly DragTracker _tracker = new(slop: 8);

    [TestMethod]
    public void MovementUnderTheSlopIsNotADrag()
    {
        _tracker.Begin();

        Assert.AreEqual(DragStep.None, _tracker.Move(3, 1, 0));
        Assert.AreEqual(DragStep.None, _tracker.Move(2, 0, 10));
        Assert.IsFalse(_tracker.IsDragging);
    }

    [TestMethod]
    public void ASidewaysMoveBeyondTheSlopStartsADragThatCountsEverythingSinceTheTouch()
    {
        _tracker.Begin();
        _tracker.Move(-4, 0, 0);

        Assert.AreEqual(DragStep.Started, _tracker.Move(-6, 1, 10));

        Assert.IsTrue(_tracker.IsDragging);
        Assert.AreEqual(-10, _tracker.TravelX, 1e-9);
    }

    [TestMethod]
    public void ADragKeepsAccumulatingTravel()
    {
        _tracker.Begin();
        _tracker.Move(-12, 0, 0);

        Assert.AreEqual(DragStep.Moved, _tracker.Move(-30, 2, 16));
        Assert.AreEqual(DragStep.Moved, _tracker.Move(5, 0, 32));

        Assert.AreEqual(-37, _tracker.TravelX, 1e-9);
    }

    [TestMethod]
    public void AMostlyVerticalMoveIsNeverADragEvenIfItTurnsSideways()
    {
        _tracker.Begin();

        Assert.AreEqual(DragStep.None, _tracker.Move(2, 12, 0));
        Assert.AreEqual(DragStep.None, _tracker.Move(-80, 0, 16));
        Assert.IsFalse(_tracker.IsDragging);
    }

    [TestMethod]
    public void ReleaseVelocityIsTheRecentSpeedInUnitsPerSecond()
    {
        _tracker.Begin();
        _tracker.Move(-10, 0, 0);
        _tracker.Move(-20, 0, 50);
        _tracker.Move(-20, 0, 100);

        Assert.IsTrue(_tracker.End(100, out var velocity));

        Assert.AreEqual(-400, velocity, 1e-6, "40 units to the left in the last 100ms");
    }

    [TestMethod]
    public void OldMovementDoesNotCountTowardsVelocity()
    {
        _tracker.Begin();
        _tracker.Move(-10, 0, 0);
        _tracker.Move(-300, 0, 20);
        _tracker.Move(-1, 0, 400);
        _tracker.Move(-1, 0, 450);

        Assert.IsTrue(_tracker.End(450, out var velocity));

        Assert.AreEqual(-20, velocity, 1e-6, "1 unit to the left in the last 50ms, the early rush is forgotten");
    }

    [TestMethod]
    public void AFingerThatRestedBeforeReleaseHasNoVelocity()
    {
        _tracker.Begin();
        _tracker.Move(-10, 0, 0);
        _tracker.Move(-50, 0, 40);

        Assert.IsTrue(_tracker.End(800, out var velocity));

        Assert.AreEqual(0, velocity);
    }

    [TestMethod]
    public void ReleasingATapIsNotADrag()
    {
        _tracker.Begin();
        _tracker.Move(1, 1, 0);

        Assert.IsFalse(_tracker.End(30, out var velocity));
        Assert.AreEqual(0, velocity);
    }

    [TestMethod]
    public void CancellingEndsADragAndIgnoresTheRestOfTheTouch()
    {
        _tracker.Begin();
        _tracker.Move(-20, 0, 0);

        Assert.IsTrue(_tracker.Cancel());
        Assert.AreEqual(DragStep.None, _tracker.Move(-30, 0, 16));
        Assert.IsFalse(_tracker.End(32, out _));
    }

    [TestMethod]
    public void CancellingWithoutADragSaysSo()
    {
        _tracker.Begin();

        Assert.IsFalse(_tracker.Cancel());
    }

    [TestMethod]
    public void TheNextTouchStartsAgain()
    {
        _tracker.Begin();
        _tracker.Move(-20, 0, 0);
        _tracker.End(10, out _);

        _tracker.Begin();

        Assert.AreEqual(DragStep.None, _tracker.Move(-2, 0, 20));
        Assert.AreEqual(DragStep.Started, _tracker.Move(-10, 0, 30));
        Assert.AreEqual(-12, _tracker.TravelX, 1e-9);
    }

    [TestMethod]
    public void MovesBeforeAnyTouchAreIgnored()
    {
        Assert.AreEqual(DragStep.None, _tracker.Move(-50, 0, 0));
        Assert.IsFalse(_tracker.IsDragging);
    }
}
