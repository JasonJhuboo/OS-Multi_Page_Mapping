using OsMapping.Models;

namespace OsMapping.UnitTests.Models;

public sealed class GridRectTests
{
    [Fact]
    public void Intersect_OverlappingRectangles_ReturnsSharedArea()
    {
        GridRect first = new GridRect(0, 0, 100, 100);
        GridRect second = new GridRect(50, 25, 150, 75);

        GridRect overlap = first.Intersect(second);

        Assert.Equal(new GridRect(50, 25, 100, 75), overlap);
    }

    [Fact]
    public void Intersect_DisjointRectangles_ReturnsEmpty()
    {
        GridRect first = new GridRect(0, 0, 100, 100);
        GridRect second = new GridRect(200, 0, 300, 100);

        GridRect overlap = first.Intersect(second);

        Assert.True(overlap.IsEmpty);
    }

    [Fact]
    public void Overlaps_RectanglesThatOnlyTouch_ReturnsFalse()
    {
        GridRect first = new GridRect(0, 0, 100, 100);
        GridRect second = new GridRect(100, 0, 200, 100);

        Assert.False(first.Overlaps(second));
    }

    [Fact]
    public void FromCorners_CornersInAnyOrder_NormalisesToWestSouthEastNorth()
    {
        GridRect rect = GridRect.FromCorners(300, 50, 100, 400);

        Assert.Equal(new GridRect(100, 50, 300, 400), rect);
    }
}
