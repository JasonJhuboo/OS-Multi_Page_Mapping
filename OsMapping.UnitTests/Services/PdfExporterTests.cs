using FakeItEasy;
using OsMapping.Models;
using OsMapping.Pdf;
using OsMapping.Services;
using OsMapping.UnitTests.TestData;

namespace OsMapping.UnitTests.Services;

public sealed class PdfExporterTests
{
    private const int PointsPrecision = 2;
    private const double A4ShortSidePoints = 595.28;
    private const double A4LongSidePoints = 841.89;
    private const double FiveMillimetresInPoints = 14.173;
    private const double WindowWidthMetres = 5000;
    private const double WindowHeightMetres = 7175;
    private const string CrownCopyright = "© Crown copyright 2026";
    private const string OtherCopyright = "© Other Publisher";

    private static readonly byte[] OutputBytes = { 9, 9, 9 };
    private static readonly GridRect SheetExtent = new GridRect(300000, 200000, 310000, 210000);
    private static readonly GridRect FarAwayExtent = new GridRect(500000, 500000, 510000, 510000);
    private static readonly PrintScale SheetPrintScale = new PrintScale(
        1 / MapSheetBuilder.OneTo25000MetresPerPoint,
        1 / MapSheetBuilder.OneTo25000MetresPerPoint);

    private readonly IPdfDocumentBuilderFactory builderFactory = A.Fake<IPdfDocumentBuilderFactory>();
    private readonly IPdfDocumentBuilder builder = A.Fake<IPdfDocumentBuilder>();
    private readonly IPdfImageStreamInspector inspector = A.Fake<IPdfImageStreamInspector>();
    private readonly List<PaperSize> addedPages = new List<PaperSize>();
    private readonly List<AffinePlacement> placements = new List<AffinePlacement>();
    private readonly List<TextStrip> textStrips = new List<TextStrip>();
    private readonly PdfExporter exporter;

    public PdfExporterTests()
    {
        A.CallTo(() => builderFactory.Create()).Returns(builder);
        A.CallTo(() => builder.Save()).Returns(OutputBytes);
        A.CallTo(() => builder.AddPage(A<double>._, A<double>._))
            .Invokes((double width, double height) => addedPages.Add(new PaperSize(width, height)));
        A.CallTo(() => builder.DrawSourcePage(A<int>._, A<PageRect>._, A<AffinePlacement>._))
            .Invokes((int handle, PageRect clip, AffinePlacement placement) => placements.Add(placement));
        A.CallTo(() => builder.DrawTextStrip(A<string>._, A<PageRect>._))
            .Invokes((string text, PageRect area) => textStrips.Add(new TextStrip(text, addedPages.Count)));
        A.CallTo(() => inspector.GetImageStreamHashes(A<byte[]>._)).Returns(new HashSet<string> { "map-image" });
        exporter = new PdfExporter(builderFactory, inspector);
    }

    [Fact]
    public void Export_PortraitLayout_AddsOneA4PortraitPagePerEnabledPage()
    {
        MapSheet sheet = new MapSheetBuilder().Covering(SheetExtent).Build();
        PageLayout layout = LayoutOf(
            PageInside(SheetExtent, 0, enabled: true),
            PageInside(SheetExtent, 1, enabled: false),
            PageInside(SheetExtent, 2, enabled: true));

        exporter.Export(RegionsFor(sheet), layout);

        Assert.Equal(2, addedPages.Count);
        foreach (PaperSize page in addedPages)
        {
            Assert.Equal(A4ShortSidePoints, page.Width, PointsPrecision);
            Assert.Equal(A4LongSidePoints, page.Height, PointsPrecision);
        }
    }

    [Fact]
    public void Export_LandscapeLayout_AddsA4PagesWithWidthAndHeightSwapped()
    {
        MapSheet sheet = new MapSheetBuilder().Covering(SheetExtent).Build();
        PrintOptions landscape = new PrintOptions(PageOrientation.Landscape, 5, 10);
        PageLayout layout = LayoutOf(landscape, PageInside(SheetExtent, 0, enabled: true));

        exporter.Export(RegionsFor(sheet), layout);

        PaperSize page = Assert.Single(addedPages);
        Assert.Equal(A4LongSidePoints, page.Width, PointsPrecision);
        Assert.Equal(A4ShortSidePoints, page.Height, PointsPrecision);
    }

    [Fact]
    public void Export_SheetUsedOnSeveralPages_IsImportedOnce()
    {
        MapSheet sheet = new MapSheetBuilder().Covering(SheetExtent).Build();
        PageLayout layout = LayoutOf(
            PageInside(SheetExtent, 0, enabled: true),
            PageInside(SheetExtent, 1, enabled: true));

        exporter.Export(RegionsFor(sheet), layout);

        A.CallTo(() => builder.ImportSourcePage(sheet.PdfBytes)).MustHaveHappenedOnceExactly();
        Assert.Equal(2, placements.Count);
    }

    [Fact]
    public void Export_RegionNotIntersectingPage_IsNeitherImportedNorDrawn()
    {
        MapSheet near = new MapSheetBuilder().Covering(SheetExtent).Build();
        MapSheet far = new MapSheetBuilder().Covering(FarAwayExtent).Build();
        PageLayout layout = LayoutOf(PageInside(SheetExtent, 0, enabled: true));

        exporter.Export(RegionsFor(near, far), layout);

        A.CallTo(() => builder.ImportSourcePage(near.PdfBytes)).MustHaveHappenedOnceExactly();
        A.CallTo(() => builder.ImportSourcePage(far.PdfBytes)).MustNotHaveHappened();
        Assert.Single(placements);
    }

    [Fact]
    public void Export_SheetsWithRepeatedCopyright_DrawsDistinctLinesOnceOnLastEnabledPage()
    {
        MapSheet first = new MapSheetBuilder().Covering(SheetExtent).WithCopyright(CrownCopyright).Build();
        MapSheet second = new MapSheetBuilder().Covering(SheetExtent).WithCopyright(CrownCopyright).Build();
        MapSheet third = new MapSheetBuilder().Covering(SheetExtent).WithCopyright(OtherCopyright).Build();
        PageLayout layout = LayoutOf(
            PageInside(SheetExtent, 0, enabled: true),
            PageInside(SheetExtent, 1, enabled: true),
            PageInside(SheetExtent, 2, enabled: false));

        exporter.Export(RegionsFor(first, second, third), layout);

        TextStrip strip = Assert.Single(textStrips);
        Assert.Equal(2, strip.PagesAddedBeforeDrawing);
        Assert.Equal(CrownCopyright + "  ·  " + OtherCopyright, strip.Text);
    }

    [Fact]
    public void Export_NoEnabledPages_ThrowsArgumentException()
    {
        MapSheet sheet = new MapSheetBuilder().Covering(SheetExtent).Build();
        PageLayout layout = LayoutOf(PageInside(SheetExtent, 0, enabled: false));

        Assert.Throws<ArgumentException>(() => exporter.Export(RegionsFor(sheet), layout));
    }

    [Fact]
    public void Export_OutputImagesDifferFromSourceImages_ThrowsLosslessCheckFailedException()
    {
        MapSheet sheet = new MapSheetBuilder().Covering(SheetExtent).Build();
        PageLayout layout = LayoutOf(PageInside(SheetExtent, 0, enabled: true));
        A.CallTo(() => inspector.GetImageStreamHashes(OutputBytes)).Returns(new HashSet<string> { "re-encoded-image" });

        Assert.Throws<LosslessCheckFailedException>(() => exporter.Export(RegionsFor(sheet), layout));
    }

    [Fact]
    public void Export_MatchingImages_ReturnsTheBuiltPdf()
    {
        MapSheet sheet = new MapSheetBuilder().Covering(SheetExtent).Build();
        PageLayout layout = LayoutOf(PageInside(SheetExtent, 0, enabled: true));

        byte[] pdf = exporter.Export(RegionsFor(sheet), layout);

        Assert.Same(OutputBytes, pdf);
    }

    [Fact]
    public void Export_WindowCornerAtSheetPageOrigin_PlacesSheetAtMarginWithUnitScale()
    {
        MapSheet sheet = new MapSheetBuilder().Covering(SheetExtent).Build();
        double west = sheet.Transform.Easting.MetresAtPageZero;
        double south = sheet.Transform.Northing.MetresAtPageZero;
        GridRect window = new GridRect(west, south, west + WindowWidthMetres, south + WindowHeightMetres);
        PageLayout layout = LayoutOf(new PageWindow(0, 0, window, true));

        exporter.Export(RegionsFor(sheet), layout);

        AffinePlacement placement = Assert.Single(placements);
        Assert.Equal(FiveMillimetresInPoints, placement.OffsetX, 3);
        Assert.Equal(FiveMillimetresInPoints, placement.OffsetY, 3);
        Assert.Equal(1, placement.ScaleX, 9);
        Assert.Equal(1, placement.ScaleY, 9);
    }

    private static PageWindow PageInside(GridRect extent, int column, bool enabled)
    {
        double west = extent.West + (column * 100);
        double south = extent.South;
        GridRect window = new GridRect(west, south, west + WindowWidthMetres, south + WindowHeightMetres);
        return new PageWindow(0, column, window, enabled);
    }

    private static PageLayout LayoutOf(params PageWindow[] pages)
    {
        return LayoutOf(new PrintOptions(PageOrientation.Portrait, 5, 10), pages);
    }

    private static PageLayout LayoutOf(PrintOptions options, params PageWindow[] pages)
    {
        return new PageLayout(pages, 1, pages.Length, options, SheetPrintScale);
    }

    private static List<SheetRegion> RegionsFor(params MapSheet[] sheets)
    {
        List<SheetRegion> regions = new List<SheetRegion>();
        foreach (MapSheet sheet in sheets)
        {
            regions.Add(new SheetRegion(sheet, sheet.Extent));
        }

        return regions;
    }

    private sealed record PaperSize(double Width, double Height);

    private sealed record TextStrip(string Text, int PagesAddedBeforeDrawing);
}
