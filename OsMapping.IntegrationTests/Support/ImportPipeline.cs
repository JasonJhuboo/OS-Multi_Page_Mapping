using OsMapping.Models;
using OsMapping.Pdf;
using OsMapping.Services;

namespace OsMapping.IntegrationTests.Support;

public static class ImportPipeline
{
    public static ISheetImporter CreateImporter()
    {
        return new SheetImporter(new PdfPigSheetReader(), new Georeferencer(), new ScaleClassifier(), new CopyrightTextFinder());
    }

    public static MapSheet ImportSample(string fileName)
    {
        ImportOutcome outcome = CreateImporter().Import(fileName, SampleSheets.Read(fileName));
        Assert.True(outcome.Succeeded, outcome.Error);
        return outcome.Sheet!;
    }
}
