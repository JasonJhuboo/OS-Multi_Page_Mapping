using OsMapping.IntegrationTests.Support;
using OsMapping.Models;

namespace OsMapping.IntegrationTests;

[Trait("Category", "Integration")]
public sealed class SheetImportIntegrationTests
{
    private const double OneKilometre = 1000;
    private const double LabelPrecisionMetres = 15;

    [Theory]
    [InlineData("1.pdf", 326, 330, 231, 237)]
    [InlineData("2.pdf", 326, 330, 226, 232)]
    [InlineData("3.pdf", 321, 325, 226, 232)]
    [InlineData("4.pdf", 321, 325, 231, 237)]
    public void Import_SampleSheet_CoversItsLabelledKilometreSquares(
        string fileName, int westLabelKm, int eastLabelKm, int southLabelKm, int northLabelKm)
    {
        MapSheet sheet = ImportPipeline.ImportSample(fileName);
        GridRect labelledArea = new GridRect(
            westLabelKm * OneKilometre,
            southLabelKm * OneKilometre,
            eastLabelKm * OneKilometre,
            northLabelKm * OneKilometre);

        Assert.True(sheet.Extent.Contains(labelledArea), $"Extent {sheet.Extent} should contain {labelledArea}");
        Assert.InRange(sheet.Extent.Width, labelledArea.Width, labelledArea.Width + (2 * OneKilometre));
        Assert.InRange(sheet.Extent.Height, labelledArea.Height, labelledArea.Height + (2 * OneKilometre));
    }

    [Fact]
    public void Import_SampleSheet_IsDetectedAsOneTo25000()
    {
        MapSheet sheet = ImportPipeline.ImportSample("1.pdf");

        Assert.Equal(OsScale.OneTo25000, sheet.Scale);
    }

    [Fact]
    public void Import_SampleSheet_ReadsTheCopyrightLine()
    {
        MapSheet sheet = ImportPipeline.ImportSample("1.pdf");

        Assert.StartsWith("© Crown copyright and database rights 2026 OS", sheet.CopyrightText);
        Assert.EndsWith("http://www.ordnancesurvey.co.uk/legal", sheet.CopyrightText);
    }

    [Fact]
    public void Import_NeighbouringSheets_AgreeOnTheGridToWithinLabelPrecision()
    {
        MapSheet topRight = ImportPipeline.ImportSample("1.pdf");
        MapSheet bottomRight = ImportPipeline.ImportSample("2.pdf");

        double westEdgeDifference = Math.Abs(topRight.Extent.West - bottomRight.Extent.West);

        Assert.True(westEdgeDifference < LabelPrecisionMetres, $"West edges differ by {westEdgeDifference:F1} m");
    }
}
