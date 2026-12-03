using ShortBox.Services;

namespace ShortBox.Test;

[TestClass]
public class FileNameParserTest
{
    [DataTestMethod]
    [DataRow("Captain America and the Winter Soldier Special 001 (2023) (Digital) (Zone-Empire).cbr", "Captain America and the Winter Soldier Special", "001")]
    [DataRow("Captain Carter 003 (2022) (Digital) (Zone-Empire).cbr", "Captain Carter", "003")]
    [DataRow("Daredevil & Echo 001 (2023) (Digital) (Zone-Empire).cbr", "Daredevil & Echo", "001")]
    [DataRow("Darkhawk 004 (2022) (Digital) (Zone-Empire).cbr", "Darkhawk", "004")]
    // Periods in the title
    [DataRow("Punisher Vs. Spider-Man 001 (2026) (Digital) (Shan-Empire).cbz", "Punisher Vs. Spider-Man", "001")]
    [DataRow("Predator vs. The Planet of the Apes 001 (2026) (Digital) (Kileko-Empire).cbz", "Predator vs. The Planet of the Apes", "001")]
    [DataRow("Challenges Of Doom - Mr. Fantastic 001 (2026) (Digital) (Lil-Empire).cbz", "Challenges Of Doom - Mr. Fantastic", "001")]
    [DataRow("What If... Spider-Man 001 (2026) (Digital) (Shan-Empire).cbz", "What If... Spider-Man", "001")]
    // Digits in the title
    [DataRow("Generation X-23 005 (2026) (Digital) (Kileko-Empire).cbz", "Generation X-23", "005")]
    [DataRow("The End 2099 004 (2026) (3 covers) (Digital) (dekabro-Empire).cbz", "The End 2099", "004")]
    [DataRow("1776 003 (2026) (Digital) (Shan-Empire).cbz", "1776", "003")]
    [DataRow("Gold '76 001 (2026) (Digital) (Shan-Empire).cbz", "Gold '76", "001")]
    // Odd shapes
    [DataRow("Amazing Spider-Man 022 (2026) (Digital) (Shan-Empire) 000.cbz", "Amazing Spider-Man", "022")]
    [DataRow("Magik & Colossus 005 )2026) (Digital) (Lil-Empire).cbz", "Magik & Colossus", "005")]
    [DataRow("Wolverine 30.cbz", "Wolverine", "30")]
    [DataRow("Batman #12 (2026).cbz", "Batman", "12")]
    [DataRow("Amazing Spider-Man 001.HU (2026).cbz", "Amazing Spider-Man", "001.HU")]
    public void FileNameParses(string fileName, string expectedSeries, string expectedNumber)
    {
        ComicFileNameParser parser = new();
        var result = parser.Parse(fileName);
        Assert.AreEqual(expectedSeries, result.Series);
        Assert.AreEqual(expectedNumber, result.Number);
    }

    [TestMethod]
    public void NameWithoutNumberKeepsSeries()
    {
        var result = new ComicFileNameParser().Parse("Captain Britain Omnibus (2026) (Digital).cbz");
        Assert.AreEqual("Captain Britain Omnibus", result.Series);
        Assert.IsNull(result.Number);
    }
}