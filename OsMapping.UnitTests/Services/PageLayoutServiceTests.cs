using OsMapping.Models;
using OsMapping.Services;

namespace OsMapping.UnitTests.Services;

public sealed class PageLayoutServiceTests
{
    private const int Precision = 6;
    private const double OneTo25000MillimetresPerMetre = 0.04;
    private const double PortraitWindowWidthMetres = 5000;
    private const double PortraitWindowHeightMetres = 7175;
    private const double DefaultOverlapMetres = 250;

    private static readonly PrintScale OneTo25000 = ScaleFromMillimetresPerMetre(OneTo25000MillimetresPerMetre, OneTo25000MillimetresPerMetre);
    private static readonly PrintOptions PortraitFiveMillimetreMargin = new PrintOptions(PageOrientation.Portrait, 5, 10);

    private readonly PageLayoutService service = new PageLayoutService();

    [Fact]
    public void Layout_EmptySelection_ThrowsArgumentException()
    {
        GridRect empty = new GridRect(1000, 1000, 1000, 2000);

        Assert.Throws<ArgumentException>(() => service.Layout(empty, PortraitFiveMillimetreMargin, OneTo25000));
    }

    [Theory]
    [InlineData(-0.1)]
    [InlineData(20.1)]
    public void Layout_MarginOutOfRange_ThrowsArgumentOutOfRangeException(double margin)
    {
        PrintOptions options = new PrintOptions(PageOrientation.Portrait, margin, 10);

        Assert.Throws<ArgumentOutOfRangeException>(() => service.Layout(SelectionOfSize(1000, 1000), options, OneTo25000));
    }

    [Theory]
    [InlineData(-0.1)]
    [InlineData(20.1)]
    public void Layout_OverlapOutOfRange_ThrowsArgumentOutOfRangeException(double overlap)
    {
        PrintOptions options = new PrintOptions(PageOrientation.Portrait, 5, overlap);

        Assert.Throws<ArgumentOutOfRangeException>(() => service.Layout(SelectionOfSize(1000, 1000), options, OneTo25000));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(20, 20)]
    public void Layout_MarginAndOverlapAtLimits_DoesNotThrow(double margin, double overlap)
    {
        PrintOptions options = new PrintOptions(PageOrientation.Portrait, margin, overlap);

        PageLayout layout = service.Layout(SelectionOfSize(1000, 1000), options, OneTo25000);

        Assert.Single(layout.Pages);
    }

    [Fact]
    public void Layout_TinySelection_ReturnsSingleEnabledPage()
    {
        PageLayout layout = service.Layout(SelectionOfSize(10, 10), PortraitFiveMillimetreMargin, OneTo25000);

        PageWindow page = Assert.Single(layout.Pages);
        Assert.Equal(1, layout.Rows);
        Assert.Equal(1, layout.Columns);
        Assert.Equal(0, page.Row);
        Assert.Equal(0, page.Column);
        Assert.True(page.Enabled);
    }

    [Fact]
    public void Layout_Portrait_EveryPageIsTheUsableSizeAtScale()
    {
        PageLayout layout = service.Layout(SelectionOfSize(20000, 30000), PortraitFiveMillimetreMargin, OneTo25000);

        foreach (PageWindow page in layout.Pages)
        {
            Assert.Equal(PortraitWindowWidthMetres, page.Area.Width, Precision);
            Assert.Equal(PortraitWindowHeightMetres, page.Area.Height, Precision);
        }
    }

    [Fact]
    public void Layout_Landscape_SwapsPageWidthAndHeight()
    {
        PrintOptions landscape = PortraitFiveMillimetreMargin.WithOrientation(PageOrientation.Landscape);

        PageLayout layout = service.Layout(SelectionOfSize(20000, 30000), landscape, OneTo25000);

        foreach (PageWindow page in layout.Pages)
        {
            Assert.Equal(PortraitWindowHeightMetres, page.Area.Width, Precision);
            Assert.Equal(PortraitWindowWidthMetres, page.Area.Height, Precision);
        }
    }

    [Fact]
    public void Layout_DifferentScalePerAxis_SizesEachAxisIndependently()
    {
        PrintScale scale = ScaleFromMillimetresPerMetre(0.04, 0.02);

        PageLayout layout = service.Layout(SelectionOfSize(100, 100), PortraitFiveMillimetreMargin, scale);

        PageWindow page = Assert.Single(layout.Pages);
        Assert.Equal(200 / 0.04, page.Area.Width, Precision);
        Assert.Equal(287 / 0.02, page.Area.Height, Precision);
    }

    [Fact]
    public void Layout_AdjacentColumns_OverlapByTheOverlapInMetres()
    {
        PageLayout layout = service.Layout(SelectionOfSize(20000, 1000), PortraitFiveMillimetreMargin, OneTo25000);

        Assert.True(layout.Columns > 1);
        for (int column = 1; column < layout.Columns; column++)
        {
            GridRect previous = PageAt(layout, 0, column - 1).Area;
            GridRect current = PageAt(layout, 0, column).Area;
            Assert.Equal(DefaultOverlapMetres, previous.East - current.West, Precision);
            Assert.Equal(previous.North, current.North, Precision);
        }
    }

    [Fact]
    public void Layout_AdjacentRows_OverlapByTheOverlapInMetres()
    {
        PageLayout layout = service.Layout(SelectionOfSize(1000, 30000), PortraitFiveMillimetreMargin, OneTo25000);

        Assert.True(layout.Rows > 1);
        for (int row = 1; row < layout.Rows; row++)
        {
            GridRect above = PageAt(layout, row - 1, 0).Area;
            GridRect below = PageAt(layout, row, 0).Area;
            Assert.Equal(DefaultOverlapMetres, below.North - above.South, Precision);
            Assert.Equal(above.West, below.West, Precision);
        }
    }

    [Fact]
    public void Layout_ZeroOverlap_AdjacentPagesAbut()
    {
        PrintOptions noOverlap = new PrintOptions(PageOrientation.Portrait, 5, 0);

        PageLayout layout = service.Layout(SelectionOfSize(12000, 16000), noOverlap, OneTo25000);

        Assert.Equal(3, layout.Columns);
        Assert.Equal(3, layout.Rows);
        Assert.Equal(PageAt(layout, 0, 0).Area.East, PageAt(layout, 0, 1).Area.West, Precision);
        Assert.Equal(PageAt(layout, 0, 0).Area.South, PageAt(layout, 1, 0).Area.North, Precision);
    }

    [Fact]
    public void Layout_SelectionExactlyFillsWholePages_DoesNotAddAnExtraPage()
    {
        double stepEasting = PortraitWindowWidthMetres - DefaultOverlapMetres;
        double stepNorthing = PortraitWindowHeightMetres - DefaultOverlapMetres;
        GridRect selection = SelectionOfSize((3 * stepEasting) + DefaultOverlapMetres, (2 * stepNorthing) + DefaultOverlapMetres);

        PageLayout layout = service.Layout(selection, PortraitFiveMillimetreMargin, OneTo25000);

        Assert.Equal(3, layout.Columns);
        Assert.Equal(2, layout.Rows);
    }

    [Fact]
    public void Layout_SelectionSlightlyLargerThanWholePages_AddsAPage()
    {
        double stepEasting = PortraitWindowWidthMetres - DefaultOverlapMetres;
        GridRect selection = SelectionOfSize((3 * stepEasting) + DefaultOverlapMetres + 1, 1000);

        PageLayout layout = service.Layout(selection, PortraitFiveMillimetreMargin, OneTo25000);

        Assert.Equal(4, layout.Columns);
    }

    [Fact]
    public void Layout_Pages_CoverTheWholeSelection()
    {
        GridRect selection = new GridRect(412345, 287654, 431234, 309876);

        PageLayout layout = service.Layout(selection, PortraitFiveMillimetreMargin, OneTo25000);

        GridRect covered = BoundsOf(layout.Pages);
        Assert.True(covered.West <= selection.West);
        Assert.True(covered.East >= selection.East);
        Assert.True(covered.South <= selection.South);
        Assert.True(covered.North >= selection.North);
    }

    [Fact]
    public void Layout_Grid_IsCentredOnTheSelection()
    {
        GridRect selection = new GridRect(412345, 287654, 431234, 309876);

        PageLayout layout = service.Layout(selection, PortraitFiveMillimetreMargin, OneTo25000);

        GridRect covered = BoundsOf(layout.Pages);
        Assert.Equal(selection.CentreEasting, covered.CentreEasting, Precision);
        Assert.Equal(selection.CentreNorthing, covered.CentreNorthing, Precision);
    }

    [Fact]
    public void Layout_Pages_AreInReadingOrderNorthToSouthThenWestToEast()
    {
        PageLayout layout = service.Layout(SelectionOfSize(12000, 16000), PortraitFiveMillimetreMargin, OneTo25000);

        Assert.Equal(layout.Rows * layout.Columns, layout.Pages.Count);
        for (int index = 0; index < layout.Pages.Count; index++)
        {
            PageWindow page = layout.Pages[index];
            Assert.Equal(index / layout.Columns, page.Row);
            Assert.Equal(index % layout.Columns, page.Column);
        }

        Assert.True(PageAt(layout, 0, 0).Area.North > PageAt(layout, 1, 0).Area.North);
        Assert.True(PageAt(layout, 0, 1).Area.West > PageAt(layout, 0, 0).Area.West);
    }

    [Fact]
    public void Layout_Result_CarriesOptionsScaleAndAllPagesEnabled()
    {
        PageLayout layout = service.Layout(SelectionOfSize(12000, 16000), PortraitFiveMillimetreMargin, OneTo25000);

        Assert.Same(PortraitFiveMillimetreMargin, layout.Options);
        Assert.Same(OneTo25000, layout.Scale);
        Assert.All(layout.Pages, page => Assert.True(page.Enabled));
    }

    private static PrintScale ScaleFromMillimetresPerMetre(double easting, double northing)
    {
        return new PrintScale(easting * PrintScale.PointsPerMillimetre, northing * PrintScale.PointsPerMillimetre);
    }

    private static GridRect SelectionOfSize(double width, double height)
    {
        double west = 400000;
        double south = 300000;
        return new GridRect(west, south, west + width, south + height);
    }

    private static PageWindow PageAt(PageLayout layout, int row, int column)
    {
        return layout.Pages[(row * layout.Columns) + column];
    }

    private static GridRect BoundsOf(IReadOnlyList<PageWindow> pages)
    {
        GridRect bounds = pages[0].Area;
        foreach (PageWindow page in pages)
        {
            bounds = new GridRect(
                Math.Min(bounds.West, page.Area.West),
                Math.Min(bounds.South, page.Area.South),
                Math.Max(bounds.East, page.Area.East),
                Math.Max(bounds.North, page.Area.North));
        }

        return bounds;
    }
}
