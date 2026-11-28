using OsMapping.Models;
using OsMapping.Services;

namespace OsMapping.UnitTests.Services;

public sealed class CoverageFitterTests
{
    private static readonly PrintScale AnyScale = new PrintScale(0.113386, 0.113386);

    private readonly CoverageFitter fitter = new CoverageFitter();

    [Fact]
    public void KeepInsideCoverage_GridSpillsPastWestEdge_SlidesEastWhileStillCoveringSelection()
    {
        GridRect selection = new GridRect(1_000, 0, 9_000, 1_000);
        PageLayout layout = LayoutOf(new GridRect(500, 0, 9_000, 1_000));
        GridRect coverage = new GridRect(800, -5_000, 20_000, 5_000);

        PageLayout fitted = fitter.KeepInsideCoverage(layout, selection, coverage);

        Assert.Equal(800, fitted.Pages[0].Area.West, 6);
        Assert.Equal(9_300, fitted.Pages[0].Area.East, 6);
    }

    [Fact]
    public void KeepInsideCoverage_FullShiftWouldUncoverSelection_ShiftsOnlyAsFarAsSelectionAllows()
    {
        GridRect selection = new GridRect(1_000, 0, 9_000, 1_000);
        PageLayout layout = LayoutOf(new GridRect(500, 0, 9_200, 1_000));
        GridRect coverage = new GridRect(1_500, -5_000, 20_000, 5_000);

        PageLayout fitted = fitter.KeepInsideCoverage(layout, selection, coverage);

        Assert.Equal(selection.West, fitted.Pages[0].Area.West, 6);
    }

    [Fact]
    public void KeepInsideCoverage_GridLargerThanCoverage_LeavesGridAlone()
    {
        GridRect selection = new GridRect(0, 0, 1_000, 1_000);
        PageLayout layout = LayoutOf(new GridRect(-500, -500, 1_500, 1_500));
        GridRect coverage = new GridRect(0, 0, 1_000, 1_000);

        PageLayout fitted = fitter.KeepInsideCoverage(layout, selection, coverage);

        Assert.Equal(layout.Pages[0].Area, fitted.Pages[0].Area);
    }

    [Fact]
    public void CountPagesWithBlankAreas_PageOverhangsEveryRegion_IsCounted()
    {
        PageLayout layout = LayoutOf(new GridRect(0, 0, 1_000, 1_000), new GridRect(900, 0, 1_900, 1_000));
        IReadOnlyList<SheetRegion> regions = new List<SheetRegion> { RegionOwning(new GridRect(0, 0, 1_500, 1_000)) };

        int count = fitter.CountPagesWithBlankAreas(layout, regions);

        Assert.Equal(1, count);
    }

    [Fact]
    public void CountPagesWithBlankAreas_DroppedPagesAreIgnored()
    {
        PageLayout layout = LayoutOf(new GridRect(5_000, 5_000, 6_000, 6_000));
        PageLayout withPageDropped = layout with { Pages = new List<PageWindow> { layout.Pages[0] with { Enabled = false } } };
        IReadOnlyList<SheetRegion> regions = new List<SheetRegion> { RegionOwning(new GridRect(0, 0, 1_000, 1_000)) };

        int count = fitter.CountPagesWithBlankAreas(withPageDropped, regions);

        Assert.Equal(0, count);
    }

    private static PageLayout LayoutOf(params GridRect[] areas)
    {
        List<PageWindow> pages = new List<PageWindow>();
        for (int column = 0; column < areas.Length; column++)
        {
            pages.Add(new PageWindow(0, column, areas[column], true));
        }

        return new PageLayout(pages, 1, areas.Length, PrintOptions.Default, AnyScale);
    }

    private static SheetRegion RegionOwning(GridRect ownedArea)
    {
        PdfSheetContent content = new PdfSheetContent(595, 842, new PageRect(0, 0, 1, 1), new List<TextRun>(), new byte[] { 0xFF, 0xD8 });
        PageToGridTransform transform = new PageToGridTransform(new AxisMapping(0, 1), new AxisMapping(0, 1));
        MapSheet sheet = new MapSheet(Guid.NewGuid(), "sheet.pdf", Array.Empty<byte>(), content, transform, OsScale.OneTo25000, string.Empty);
        return new SheetRegion(sheet, ownedArea);
    }
}
