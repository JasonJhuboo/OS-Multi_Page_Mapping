using OsMapping.IntegrationTests.Support;
using OsMapping.Models;
using OsMapping.Pdf;
using OsMapping.Services;

namespace OsMapping.IntegrationTests;

[Trait("Category", "Integration")]
public sealed class ExportIntegrationTests
{
    private static readonly string[] SampleFileNames = { "3.pdf", "1.pdf", "4.pdf", "2.pdf" };

    [Fact]
    public void Export_SelectionAcrossAllFourSheets_ProducesLosslessPdfWithOnePagePerEnabledWindow()
    {
        MosaicService mosaic = LoadAllSamples();
        GridRect selection = new GridRect(322_500, 228_000, 328_500, 234_000);
        PageLayout layout = new PageLayoutService().Layout(selection, PrintOptions.Default, mosaic.SessionPrintScale!);
        PdfPigImageStreamInspector inspector = new PdfPigImageStreamInspector();
        PdfExporter exporter = new PdfExporter(new PdfSharpDocumentBuilderFactory(), inspector);

        byte[] pdf = exporter.Export(mosaic.GetSheetRegions(), layout);

        Assert.Equal(layout.Pages.Count, CountPages(pdf));
        WriteForManualInspection("export-all-four-sheets.pdf", pdf);
    }

    [Fact]
    public void ExportCalibrationPage_AtSessionScale_ProducesOneA4Page()
    {
        MosaicService mosaic = LoadAllSamples();
        CalibrationPageExporter exporter = new CalibrationPageExporter(new PdfSharpDocumentBuilderFactory());

        byte[] pdf = exporter.Export(mosaic.SessionPrintScale!, mosaic.SessionScale!.Value, PrintOptions.DefaultMarginMillimetres);

        Assert.Equal(1, CountPages(pdf));
        WriteForManualInspection("calibration-page.pdf", pdf);
    }

    [Fact]
    public void Mosaic_FourSamplesInAnyOrder_FormATwoByTwoBlock()
    {
        MosaicService mosaic = LoadAllSamples();

        GridRect extent = mosaic.Extent!;

        Assert.InRange(extent.West, 320_500, 321_000);
        Assert.InRange(extent.East, 330_000, 330_500);
        Assert.InRange(extent.South, 225_000, 226_000);
        Assert.InRange(extent.North, 237_000, 237_500);
    }

    private static MosaicService LoadAllSamples()
    {
        MosaicService mosaic = new MosaicService();
        foreach (string fileName in SampleFileNames)
        {
            ImportOutcome outcome = mosaic.Add(ImportPipeline.ImportSample(fileName));
            Assert.True(outcome.Succeeded, outcome.Error);
        }

        return mosaic;
    }

    private static int CountPages(byte[] pdf)
    {
        using UglyToad.PdfPig.PdfDocument document = UglyToad.PdfPig.PdfDocument.Open(pdf);
        return document.NumberOfPages;
    }

    private static void WriteForManualInspection(string fileName, byte[] pdf)
    {
        string folder = Path.Combine(Path.GetTempPath(), "OsMappingIntegration");
        Directory.CreateDirectory(folder);
        File.WriteAllBytes(Path.Combine(folder, fileName), pdf);
    }
}
