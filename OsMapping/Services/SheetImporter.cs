using OsMapping.Models;
using OsMapping.Pdf;

namespace OsMapping.Services;

public sealed class SheetImporter : ISheetImporter
{
    private readonly IPdfSheetReader reader;
    private readonly IGeoreferencer georeferencer;
    private readonly IScaleClassifier scaleClassifier;
    private readonly ICopyrightTextFinder copyrightTextFinder;

    public SheetImporter(
        IPdfSheetReader reader,
        IGeoreferencer georeferencer,
        IScaleClassifier scaleClassifier,
        ICopyrightTextFinder copyrightTextFinder)
    {
        this.reader = reader;
        this.georeferencer = georeferencer;
        this.scaleClassifier = scaleClassifier;
        this.copyrightTextFinder = copyrightTextFinder;
    }

    public ImportOutcome Import(string fileName, byte[] pdfBytes)
    {
        try
        {
            PdfSheetContent content = reader.Read(pdfBytes);
            PageToGridTransform transform = georeferencer.Georeference(content);
            OsScale scale = scaleClassifier.Classify(transform);
            string copyrightText = copyrightTextFinder.Find(content.TextRuns);
            MapSheet sheet = new MapSheet(Guid.NewGuid(), fileName, pdfBytes, content, transform, scale, copyrightText);
            return ImportOutcome.Success(sheet);
        }
        catch (GeoreferenceException exception)
        {
            return ImportOutcome.Failure(fileName, $"Could not line up the grid: {exception.Message}");
        }
        catch (UnsupportedScaleException exception)
        {
            return ImportOutcome.Failure(fileName, exception.Message);
        }
        catch (Exception exception)
        {
            return ImportOutcome.Failure(fileName, $"Could not read this PDF as an OS map sheet: {exception.Message}");
        }
    }
}
