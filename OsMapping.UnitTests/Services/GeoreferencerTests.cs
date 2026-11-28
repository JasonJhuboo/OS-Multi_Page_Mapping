using OsMapping.Models;
using OsMapping.Services;
using OsMapping.UnitTests.TestData;

namespace OsMapping.UnitTests.Services;

public sealed class GeoreferencerTests
{
    private const double MetresTolerance = 5;
    private const double PointsPerKilometreTolerance = 0.2;
    private const double ExpectedPointsPerKilometre = 113.3;

    private readonly Georeferencer georeferencer = new Georeferencer();

    [Fact]
    public void Georeference_Sheet1_MapsCentreOfEastingLabel26To326Kilometres()
    {
        PdfSheetContent content = Sheet1Fixture.CreateBuilder().Build();

        PageToGridTransform transform = georeferencer.Georeference(content);

        Assert.Equal(326000, transform.Easting.ToMetres(Sheet1Fixture.Label26CentreX), MetresTolerance);
    }

    [Fact]
    public void Georeference_Sheet1_MapsCentreOfNorthingLabel37To237Kilometres()
    {
        PdfSheetContent content = Sheet1Fixture.CreateBuilder().Build();

        PageToGridTransform transform = georeferencer.Georeference(content);

        Assert.Equal(237000, transform.Northing.ToMetres(Sheet1Fixture.Label37CentreY), MetresTolerance);
    }

    [Fact]
    public void Georeference_Sheet1_HasAbout113PointsPerKilometreOnBothAxes()
    {
        PdfSheetContent content = Sheet1Fixture.CreateBuilder().Build();

        PageToGridTransform transform = georeferencer.Georeference(content);

        Assert.Equal(ExpectedPointsPerKilometre, transform.Easting.PointsPerMetre * 1000, PointsPerKilometreTolerance);
        Assert.Equal(ExpectedPointsPerKilometre, transform.Northing.PointsPerMetre * 1000, PointsPerKilometreTolerance);
    }

    [Fact]
    public void Georeference_NoGridSquareLetters_ThrowsGeoreferenceException()
    {
        PdfSheetContent content = Sheet1Fixture.CreateBuilder().Without("SO").Build();

        Assert.Throws<GeoreferenceException>(() => georeferencer.Georeference(content));
    }

    [Fact]
    public void Georeference_GridLettersInsideTheMapFrame_AreIgnored()
    {
        PdfSheetContent content = Sheet1Fixture.CreateBuilder()
            .WithRun("ST", 300, 400, 315, 410)
            .Build();

        PageToGridTransform transform = georeferencer.Georeference(content);

        Assert.Equal(326_000, transform.Easting.ToMetres(Sheet1Fixture.Label26CentreX), MetresTolerance);
    }

    [Fact]
    public void Georeference_TwoDifferentGridSquaresAroundTheFrame_ThrowsGeoreferenceException()
    {
        PdfSheetContent content = Sheet1Fixture.CreateBuilder()
            .WithRun("ST", 8.62, 403.09, 23.50, 411.05)
            .Build();

        Assert.Throws<GeoreferenceException>(() => georeferencer.Georeference(content));
    }

    [Fact]
    public void Georeference_OnlyOneEastingLabel_ThrowsGeoreferenceException()
    {
        PdfSheetContent content = Sheet1Fixture.CreateBuilder()
            .Without("27")
            .Without("28")
            .Without("29")
            .Without("30")
            .Build();

        Assert.Throws<GeoreferenceException>(() => georeferencer.Georeference(content));
    }

    [Fact]
    public void Georeference_EastingLabelsCrossingA100KilometreBoundary_AreUnwrapped()
    {
        PdfSheetContentBuilder builder = Sheet1Fixture.CreateBuilder()
            .Without("26")
            .Without("27")
            .Without("28")
            .Without("29")
            .Without("30");
        Sheet1Fixture.AddEastingLabel(builder, "98", 75.24, 85.80);
        Sheet1Fixture.AddEastingLabel(builder, "99", 188.49, 199.05);
        Sheet1Fixture.AddEastingLabel(builder, "00", 301.74, 312.30);
        Sheet1Fixture.AddEastingLabel(builder, "01", 414.99, 425.55);

        PageToGridTransform transform = georeferencer.Georeference(builder.Build());

        Assert.Equal(398000, transform.Easting.ToMetres(Sheet1Fixture.Label26CentreX), MetresTolerance);
        Assert.Equal(ExpectedPointsPerKilometre, transform.Easting.PointsPerMetre * 1000, PointsPerKilometreTolerance);
    }
}
