using OsMapping.Models;

namespace OsMapping.UnitTests.Models;

public sealed class GridRectSnapTests
{
    [Fact]
    public void ExpandToMultipleOf_Kilometre_RoundsEachEdgeOutward()
    {
        GridRect drawn = new GridRect(322_400, 228_900, 327_100, 233_050);

        GridRect snapped = drawn.ExpandToMultipleOf(1000);

        Assert.Equal(new GridRect(322_000, 228_000, 328_000, 234_000), snapped);
    }

    [Fact]
    public void ExpandToMultipleOf_EdgesAlreadyOnKilometres_AreUnchanged()
    {
        GridRect drawn = new GridRect(322_000, 228_000, 328_000, 234_000);

        GridRect snapped = drawn.ExpandToMultipleOf(1000);

        Assert.Equal(drawn, snapped);
    }
}
