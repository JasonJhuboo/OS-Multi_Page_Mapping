using OsMapping.Models;
using OsMapping.Services;

namespace OsMapping.UnitTests.Services;

public sealed class CopyrightTextFinderTests
{
    private readonly CopyrightTextFinder finder = new CopyrightTextFinder();

    [Fact]
    public void Find_WordsOnCopyrightLineInAnyOrder_JoinsThemLeftToRight()
    {
        List<TextRun> runs = new List<TextRun>
        {
            Run("2026", 175, 10.2),
            Run("©", 100, 10),
            Run("copyright", 135, 10.4),
            Run("Crown", 106, 10),
        };

        string text = finder.Find(runs);

        Assert.Equal("© Crown copyright 2026", text);
    }

    [Fact]
    public void Find_WordsOnOtherLines_AreExcluded()
    {
        List<TextRun> runs = new List<TextRun>
        {
            Run("©", 100, 10),
            Run("Crown", 106, 10),
            Run("Scale", 106, 30),
            Run("1:25000", 140, 2),
        };

        string text = finder.Find(runs);

        Assert.Equal("© Crown", text);
    }

    [Fact]
    public void Find_NoCopyrightSymbol_ReturnsEmptyString()
    {
        List<TextRun> runs = new List<TextRun>
        {
            Run("Crown", 106, 10),
            Run("copyright", 135, 10),
        };

        string text = finder.Find(runs);

        Assert.Equal(string.Empty, text);
    }

    private static TextRun Run(string text, double left, double bottom)
    {
        double widthPoints = text.Length * 4;
        return new TextRun(text, new PageRect(left, bottom, left + widthPoints, bottom + 6));
    }
}
