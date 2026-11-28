using OsMapping.Models;
using OsMapping.Services;
using OsMapping.UnitTests.TestData;

namespace OsMapping.UnitTests.Services;

public sealed class MosaicServiceTests
{
    private const int Precision = 6;
    private const double FrameLineAllowanceMetres = 1.5 * MapSheetBuilder.OneTo25000MetresPerPoint;

    private static readonly GridRect HomeExtent = new GridRect(300000, 200000, 310000, 210000);
    private static readonly GridRect EastNeighbourExtent = new GridRect(309000, 200000, 319000, 210000);
    private static readonly GridRect NorthNeighbourExtent = new GridRect(300000, 209000, 310000, 219000);
    private static readonly GridRect NorthEastCornerExtent = new GridRect(309000, 209000, 319000, 219000);

    private readonly MosaicService mosaic = new MosaicService();

    [Fact]
    public void SessionScale_NoSheets_IsNull()
    {
        Assert.Null(mosaic.SessionScale);
        Assert.Null(mosaic.Extent);
    }

    [Fact]
    public void Add_FirstSheet_SetsSessionScale()
    {
        MapSheet sheet = new MapSheetBuilder().WithScale(OsScale.OneTo50000).Build();

        ImportOutcome outcome = mosaic.Add(sheet);

        Assert.True(outcome.Succeeded);
        Assert.Equal(OsScale.OneTo50000, mosaic.SessionScale);
    }

    [Fact]
    public void Add_SheetCoveringTheSameAreaAsALoadedSheet_IsRejected()
    {
        MapSheet first = new MapSheetBuilder().Covering(HomeExtent).WithFileName("1.pdf").Build();
        MapSheet again = new MapSheetBuilder().Covering(HomeExtent).WithFileName("1 (copy).pdf").Build();
        mosaic.Add(first);

        ImportOutcome outcome = mosaic.Add(again);

        Assert.False(outcome.Succeeded);
        Assert.Contains("1.pdf", outcome.Error);
        Assert.Single(mosaic.Sheets);
    }

    [Fact]
    public void Add_SheetOfDifferentScale_IsRejectedAndExistingSheetsKept()
    {
        MapSheet first = new MapSheetBuilder().WithScale(OsScale.OneTo25000).Build();
        MapSheet different = new MapSheetBuilder().WithScale(OsScale.OneTo50000).WithFileName("other.pdf").Build();
        mosaic.Add(first);

        ImportOutcome outcome = mosaic.Add(different);

        Assert.False(outcome.Succeeded);
        Assert.Equal("other.pdf", outcome.FileName);
        Assert.False(string.IsNullOrWhiteSpace(outcome.Error));
        MapSheet kept = Assert.Single(mosaic.Sheets);
        Assert.Same(first, kept);
    }

    [Fact]
    public void Remove_KnownSheet_RemovesOnlyThatSheet()
    {
        MapSheet home = SheetCovering(HomeExtent);
        MapSheet neighbour = SheetCovering(EastNeighbourExtent);

        mosaic.Remove(home.Id);

        MapSheet remaining = Assert.Single(mosaic.Sheets);
        Assert.Same(neighbour, remaining);
        Assert.Null(mosaic.Find(home.Id));
    }

    [Fact]
    public void Clear_WithSheets_RemovesAllSheetsAndSessionScale()
    {
        SheetCovering(HomeExtent);
        SheetCovering(EastNeighbourExtent);

        mosaic.Clear();

        Assert.Empty(mosaic.Sheets);
        Assert.Null(mosaic.SessionScale);
    }

    [Fact]
    public void Extent_SeveralSheets_IsTheUnionOfTheirExtents()
    {
        SheetCovering(HomeExtent);
        SheetCovering(NorthEastCornerExtent);

        GridRect? extent = mosaic.Extent;

        Assert.NotNull(extent);
        AssertRectEqual(new GridRect(300000, 200000, 319000, 219000), extent);
    }

    [Fact]
    public void GetSheetRegions_IsolatedSheet_OwnsItsMapAreaInsideTheFrameLine()
    {
        MapSheet sheet = SheetCovering(HomeExtent);

        SheetRegion region = Assert.Single(mosaic.GetSheetRegions());

        Assert.Same(sheet, region.Sheet);
        AssertRectEqual(Inset(HomeExtent, FrameLineAllowanceMetres), region.OwnedArea);
    }

    [Fact]
    public void GetSheetRegions_SideBySideSheets_AreCutAtTheOverlapMidline()
    {
        MapSheet west = SheetCovering(HomeExtent);
        MapSheet east = SheetCovering(EastNeighbourExtent);

        IReadOnlyList<SheetRegion> regions = mosaic.GetSheetRegions();

        GridRect westOwned = OwnedAreaOf(regions, west);
        GridRect eastOwned = OwnedAreaOf(regions, east);
        Assert.Equal(309500, westOwned.East, Precision);
        Assert.Equal(309500, eastOwned.West, Precision);
        Assert.Equal(west.MapAreaInsideFrameLine.West, westOwned.West, Precision);
        Assert.Equal(east.MapAreaInsideFrameLine.East, eastOwned.East, Precision);
        Assert.Equal(west.MapAreaInsideFrameLine.North, westOwned.North, Precision);
    }

    [Fact]
    public void GetSheetRegions_StackedSheets_AreCutAtTheOverlapMidline()
    {
        MapSheet south = SheetCovering(HomeExtent);
        MapSheet north = SheetCovering(NorthNeighbourExtent);

        IReadOnlyList<SheetRegion> regions = mosaic.GetSheetRegions();

        GridRect southOwned = OwnedAreaOf(regions, south);
        GridRect northOwned = OwnedAreaOf(regions, north);
        Assert.Equal(209500, southOwned.North, Precision);
        Assert.Equal(209500, northOwned.South, Precision);
        Assert.Equal(south.MapAreaInsideFrameLine.East, southOwned.East, Precision);
    }

    [Fact]
    public void GetSheetRegions_SheetsOverlappingOnlyAtACorner_AreNotCut()
    {
        MapSheet home = SheetCovering(HomeExtent);
        MapSheet corner = SheetCovering(NorthEastCornerExtent);

        IReadOnlyList<SheetRegion> regions = mosaic.GetSheetRegions();

        AssertRectEqual(home.MapAreaInsideFrameLine, OwnedAreaOf(regions, home));
        AssertRectEqual(corner.MapAreaInsideFrameLine, OwnedAreaOf(regions, corner));
    }

    private MapSheet SheetCovering(GridRect extent)
    {
        MapSheet sheet = new MapSheetBuilder().Covering(extent).Build();
        mosaic.Add(sheet);
        return sheet;
    }

    private static GridRect OwnedAreaOf(IReadOnlyList<SheetRegion> regions, MapSheet sheet)
    {
        foreach (SheetRegion region in regions)
        {
            if (region.Sheet.Id == sheet.Id)
            {
                return region.OwnedArea;
            }
        }

        throw new InvalidOperationException($"No region for sheet {sheet.FileName}.");
    }

    private static GridRect Inset(GridRect rect, double metres)
    {
        return new GridRect(rect.West + metres, rect.South + metres, rect.East - metres, rect.North - metres);
    }

    private static void AssertRectEqual(GridRect expected, GridRect? actual)
    {
        Assert.NotNull(actual);
        Assert.Equal(expected.West, actual.West, Precision);
        Assert.Equal(expected.South, actual.South, Precision);
        Assert.Equal(expected.East, actual.East, Precision);
        Assert.Equal(expected.North, actual.North, Precision);
    }
}
