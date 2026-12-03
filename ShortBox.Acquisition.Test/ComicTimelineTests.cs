using ShortBox.Azure.Comic;

namespace ShortBox.Acquisition.Test;

[TestClass]
public class ComicTimelineTests
{
    private const double Step = 1.0 / 120;

    private static IEnumerable<double> EveryStep()
    {
        for (var t = 0.0; t < ComicTimeline.LoopSeconds; t += Step)
        {
            yield return t;
        }
    }

    private static double Distance(ComicPoint a, ComicPoint b) => Math.Sqrt(Math.Pow(a.X - b.X, 2) + Math.Pow(a.Y - b.Y, 2));

    [TestMethod]
    public void ItStartsWithABlankPageAndNoPencil()
    {
        var frame = ComicTimeline.Sample(0);
        Assert.AreEqual(0, frame.PageIndex);
        Assert.AreEqual(0, frame.Outline);
        Assert.AreEqual(0, frame.FilledPanels);
        Assert.AreEqual(-1, frame.ActivePanel);
        Assert.IsFalse(frame.PencilVisible);
        Assert.AreEqual(0, frame.Figure);
        Assert.AreEqual(0, frame.Turn);
    }

    [TestMethod]
    public void TheLoopIsAWholeNumberOfPages()
    {
        Assert.AreEqual(ComicLayouts.All.Count * ComicTimeline.PageSeconds, ComicTimeline.LoopSeconds, 1e-9);
    }

    [TestMethod]
    public void ItLoopsBackToTheStart()
    {
        foreach (var t in new[] { 0.3, 1.7, 6.2, 13.9 })
        {
            var now = ComicTimeline.Sample(t);
            var later = ComicTimeline.Sample(t + ComicTimeline.LoopSeconds * 3);
            Assert.AreEqual(now.PageIndex, later.PageIndex);
            Assert.AreEqual(now.FilledPanels, later.FilledPanels);
            Assert.AreEqual(now.Outline, later.Outline, 1e-6);
            Assert.AreEqual(now.Pencil.X, later.Pencil.X, 1e-6);
        }
    }

    [TestMethod]
    public void NegativeAndNonFiniteTimesAreHandled()
    {
        Assert.AreEqual(ComicLayouts.All.Count - 1, ComicTimeline.Sample(-0.01).PageIndex);
        Assert.AreEqual(0, ComicTimeline.Sample(double.NaN).PageIndex);
        Assert.AreEqual(0, ComicTimeline.Sample(double.PositiveInfinity).PageIndex);
    }

    [TestMethod]
    public void WithinAPageEachStepComesAfterTheLast()
    {
        for (var page = 0; page < ComicLayouts.All.Count; page++)
        {
            var origin = page * ComicTimeline.PageSeconds;
            var last = ComicTimeline.Sample(origin);
            for (var t = Step; t < ComicTimeline.PageSeconds - Step; t += Step)
            {
                var frame = ComicTimeline.Sample(origin + t);
                Assert.AreEqual(page, frame.PageIndex);
                Assert.IsTrue(frame.Outline >= last.Outline, $"outline went back at {t:F3}s");
                Assert.IsTrue(frame.FilledPanels >= last.FilledPanels, $"a filled panel was lost at {t:F3}s");
                Assert.IsTrue(frame.Turn >= last.Turn, $"the page turned back at {t:F3}s");
                Assert.IsTrue(frame.GlyphProgress >= last.GlyphProgress, $"the balloon un-said something at {t:F3}s");
                last = frame;
            }
        }
    }

    [TestMethod]
    public void PanelsAreOnlyFilledOnceTheirBordersAreDrawn()
    {
        foreach (var t in EveryStep())
        {
            var frame = ComicTimeline.Sample(t);
            if (frame.FilledPanels > 0 || frame.ActivePanel >= 0)
            {
                Assert.AreEqual(1, frame.Outline, $"filling started before the borders were done at {t:F3}s");
            }
        }
    }

    [TestMethod]
    public void EveryPanelIsFilledBeforeTheFigureAppearsAndTheFigureBeforeThePageTurns()
    {
        foreach (var t in EveryStep())
        {
            var frame = ComicTimeline.Sample(t);
            if (frame.Figure > 0)
            {
                Assert.AreEqual(frame.Layout.Panels.Length, frame.FilledPanels, $"figure came early at {t:F3}s");
            }

            if (frame.Turn > 0)
            {
                Assert.AreEqual(1, frame.Figure, 1e-9, $"page turned before the figure settled at {t:F3}s");
                Assert.AreEqual(1, frame.GlyphProgress, 1e-9);
            }
        }
    }

    [TestMethod]
    public void ThePageHasFinishedTurningWhenTheNextOneStartsBlank()
    {
        var justBefore = ComicTimeline.Sample(ComicTimeline.PageSeconds - 1e-6);
        Assert.AreEqual(1, justBefore.Turn, 1e-6);

        var justAfter = ComicTimeline.Sample(ComicTimeline.PageSeconds + 1e-6);
        Assert.AreEqual(1, justAfter.PageIndex);
        Assert.AreEqual(0, justAfter.FilledPanels);
        Assert.AreEqual(0, justAfter.Turn);
    }

    [TestMethod]
    public void TheLastPageTurnsIntoTheFirst()
    {
        var first = ComicTimeline.Sample(ComicTimeline.LoopSeconds + 1e-6);
        Assert.AreEqual(0, first.PageIndex);
        Assert.AreEqual(0, first.FilledPanels);
    }

    [TestMethod]
    public void ThePencilNeverJumpsWhileItIsOnThePage()
    {
        // Fast enough to scribble but not to teleport: a step is a 120th of a second, so this is around 800 page units a second.
        const double MaxPerStep = 7;
        var previous = ComicTimeline.Sample(0);
        foreach (var t in EveryStep().Skip(1))
        {
            var frame = ComicTimeline.Sample(t);
            if (frame.PencilVisible && previous.PencilVisible)
            {
                Assert.IsTrue(Distance(previous.Pencil, frame.Pencil) < MaxPerStep, $"pencil jumped at {t:F3}s");
            }

            previous = frame;
        }
    }

    [TestMethod]
    public void ThePencilComesInFromRestAndLeavesToIt()
    {
        foreach (var page in Enumerable.Range(0, ComicLayouts.All.Count))
        {
            var origin = page * ComicTimeline.PageSeconds;
            var appears = EveryStep().Select(t => ComicTimeline.Sample(origin + t))
                .TakeWhile(f => f.PageIndex == page)
                .First(f => f.PencilVisible);
            Assert.IsTrue(Distance(appears.Pencil, ComicTimeline.PencilRest) < 8, $"page {page}: the pencil appeared away from rest");
        }

        var gone = EveryStep().Select(ComicTimeline.Sample).Where(f => !f.PencilVisible && f.Figure > 0).First();
        Assert.IsTrue(Distance(gone.Pencil, ComicTimeline.PencilRest) < 1e-6);
    }

    [TestMethod]
    public void ThePencilStaysInsideThePanelItIsFilling()
    {
        foreach (var t in EveryStep())
        {
            var frame = ComicTimeline.Sample(t);
            if (frame.ActivePanel < 0 || frame.ActiveFill <= 0)
            {
                continue;
            }

            var panel = frame.Layout.Panels[frame.ActivePanel];
            Assert.IsTrue(frame.Pencil.X >= panel.X - 1e-6 && frame.Pencil.X <= panel.Right + 1e-6, $"pencil left the panel sideways at {t:F3}s");
            Assert.IsTrue(frame.Pencil.Y >= panel.Y && frame.Pencil.Y <= panel.Bottom, $"pencil left the panel vertically at {t:F3}s");
        }
    }

    [TestMethod]
    public void StrokesZigzagDownThePanel()
    {
        var panel = new ComicRect(10, 20, 40, 36);
        var count = ComicTimeline.StrokeCount(panel);
        Assert.AreEqual(4, count);

        // Half way across the first stroke it is moving right, half way across the second it is moving left. (The rest of
        // each stroke is the glide down to the next, so "half way across" is just under half of the stroke's time.)
        var firstHalf = ComicTimeline.PencilAt(panel, 0.425 / count);
        Assert.AreEqual(30, firstHalf.X, 1e-9);
        var secondHalf = ComicTimeline.PencilAt(panel, 1.425 / count);
        Assert.AreEqual(30, secondHalf.X, 1e-9);
        Assert.IsTrue(secondHalf.Y > firstHalf.Y);

        // The first stroke ends at the right, so the second starts there, and at the height of the second's first point.
        var endOfFirst = ComicTimeline.PencilAt(panel, 1.0 / count - 1e-9);
        var startOfSecond = ComicTimeline.PencilAt(panel, 1.0 / count + 1e-9);
        Assert.AreEqual(50, endOfFirst.X, 1e-6);
        Assert.AreEqual(50, startOfSecond.X, 1e-6);
        Assert.AreEqual(endOfFirst.Y, startOfSecond.Y, 1e-6);
    }

    [TestMethod]
    public void FillProgressCountsWholeStrokesAndPartOfTheNext()
    {
        var panel = new ComicRect(0, 0, 40, 36);
        // Two strokes and 0.425 of the third's time, which is half way across it (the stroke's last part is the glide down).
        var (strokes, along) = ComicTimeline.FillProgress(panel, 2.425 / 4);
        Assert.AreEqual(2, strokes);
        Assert.AreEqual(0.5, along, 1e-9);

        // A stroke is filled all the way across before the pencil glides to the next.
        Assert.AreEqual(1, ComicTimeline.FillProgress(panel, 2.9 / 4).Along, 1e-9);

        Assert.AreEqual((0, 0.0), ComicTimeline.FillProgress(panel, -1));
        Assert.AreEqual((4, 0.0), ComicTimeline.FillProgress(panel, 5));
    }

    [TestMethod]
    public void ThePencilEndsInsideEachPanel()
    {
        foreach (var layout in ComicLayouts.All)
        {
            foreach (var panel in layout.Panels)
            {
                var end = ComicTimeline.PencilAt(panel, 1);
                Assert.IsTrue(end.X >= panel.X && end.X <= panel.Right);
                Assert.IsTrue(end.Y > panel.Y && end.Y < panel.Bottom);
            }
        }
    }

    [TestMethod]
    public void EveryLayoutFitsOnThePageWithoutOverlap()
    {
        foreach (var layout in ComicLayouts.All)
        {
            Assert.IsTrue(layout.FigurePanel >= 0 && layout.FigurePanel < layout.Panels.Length);
            for (var i = 0; i < layout.Panels.Length; i++)
            {
                var a = layout.Panels[i];
                Assert.IsTrue(a.X >= 0 && a.Y >= 0 && a.Right <= ComicLayouts.PageWidth && a.Bottom <= ComicLayouts.PageHeight, $"panel {i} is off the page");
                for (var j = i + 1; j < layout.Panels.Length; j++)
                {
                    var b = layout.Panels[j];
                    var overlaps = a.X < b.Right && b.X < a.Right && a.Y < b.Bottom && b.Y < a.Bottom;
                    Assert.IsFalse(overlaps, $"panels {i} and {j} overlap");
                }
            }
        }
    }
}
