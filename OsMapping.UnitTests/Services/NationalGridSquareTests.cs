using OsMapping.Services;

namespace OsMapping.UnitTests.Services;

public sealed class NationalGridSquareTests
{
    [Theory]
    [InlineData("SO", 300000, 200000)]
    [InlineData("TQ", 500000, 100000)]
    [InlineData("NN", 200000, 700000)]
    [InlineData("SV", 0, 0)]
    [InlineData("HP", 400000, 1200000)]
    public void TryParse_ValidLetters_ReturnsSouthWestCorner(string letters, double expectedWest, double expectedSouth)
    {
        bool parsed = NationalGridSquare.TryParse(letters, out NationalGridSquare? square);

        Assert.True(parsed);
        Assert.NotNull(square);
        Assert.Equal(expectedWest, square.WestMetres);
        Assert.Equal(expectedSouth, square.SouthMetres);
    }

    [Theory]
    [InlineData("SI")]
    [InlineData("S")]
    [InlineData("ZZ")]
    [InlineData("SOX")]
    [InlineData("so")]
    public void TryParse_InvalidLetters_ReturnsFalse(string letters)
    {
        bool parsed = NationalGridSquare.TryParse(letters, out NationalGridSquare? square);

        Assert.False(parsed);
        Assert.Null(square);
    }
}
