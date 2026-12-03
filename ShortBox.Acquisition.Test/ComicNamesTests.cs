using ShortBox.Services;

namespace ShortBox.Acquisition.Test;

[TestClass]
public class ComicNamesTests
{
    [DataTestMethod]
    [DataRow("Wade Wilson - Deadpool", "Wade Wilson: Deadpool")]
    [DataRow("Wade Wilson: Deadpool", "Wade Wilson: Deadpool")]
    [DataRow("Spider-Man - Long Way Home", "Spider-Man: Long Way Home")]
    [DataRow("Spider-Man-Hulk - Fire And Brimstone", "Spider-Man-Hulk: Fire And Brimstone")]
    [DataRow("Fantastic Four - First Foes - Dragon Man", "Fantastic Four: First Foes - Dragon Man")]
    [DataRow("Alien: King Killer - Part 2", "Alien: King Killer - Part 2")]
    [DataRow("Wolverine (2026)", "Wolverine")]
    [DataRow("  Black   Panther  &  Namor - Doomed ", "Black Panther & Namor: Doomed")]
    [DataRow("Punisher Vs. Spider-Man", "Punisher Vs. Spider-Man")]
    [DataRow("X-Men '97", "X-Men '97")]
    [DataRow("", "")]
    public void NormalizesSeries(string input, string expected) =>
        Assert.AreEqual(expected, ComicNames.NormalizeSeries(input));

    [DataTestMethod]
    [DataRow("003", "3")]
    [DataRow("01", "1")]
    [DataRow("12", "12")]
    [DataRow("1000", "1000")]
    [DataRow("000", "0")]
    [DataRow("0.5", "0.5")]
    [DataRow("001.HU", "1.HU")]
    [DataRow("#7", "7")]
    [DataRow(" 05 ", "5")]
    public void NormalizesNumbers(string input, string expected) =>
        Assert.AreEqual(expected, ComicNames.NormalizeNumber(input));

    [DataTestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow("  ")]
    [DataRow("[nn]")]
    public void NoNumberIsNull(string? input) => Assert.IsNull(ComicNames.NormalizeNumber(input));

    [TestMethod]
    public void ReusesTheSpellingTheLibraryAlreadyHas()
    {
        var known = new Dictionary<string, string> { [ComicNames.SeriesKey("Jeff The Land Shark: Superstar")] = "Jeff The Land Shark: Superstar" };

        Assert.AreEqual("Jeff The Land Shark: Superstar", ComicNames.UseKnownSpelling("Jeff the Land Shark: Superstar", known));
        Assert.AreEqual("Alias: Red Band", ComicNames.UseKnownSpelling("Alias: Red Band", known));
        Assert.AreEqual("Alias: Red Band", ComicNames.UseKnownSpelling("ALIAS: RED BAND", known), "the first spelling seen wins");
    }

    [TestMethod]
    public void TheIsPartOfTheNameWhenReusingSpellings()
    {
        var known = new Dictionary<string, string> { [ComicNames.SeriesKey("Avengers")] = "Avengers" };

        Assert.AreEqual("The Avengers", ComicNames.UseKnownSpelling("The Avengers", known));
    }

    [TestMethod]
    public void OrdersIssuesByValue()
    {
        var books = new[] { "10", "2", "1.HU", "1", null, "0.5", "100" }
            .Select((n, i) => new Book { Id = new(i), FileName = $"f{i}.cbz", Number = n });

        var ordered = ComicNames.InIssueOrder(books).Select(b => b.Number).ToArray();

        CollectionAssert.AreEqual(new[] { null, "0.5", "1", "1.HU", "2", "10", "100" }, ordered);
    }
}
