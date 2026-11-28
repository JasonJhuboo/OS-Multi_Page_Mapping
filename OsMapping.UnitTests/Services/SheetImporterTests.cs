using FakeItEasy;
using OsMapping.Models;
using OsMapping.Pdf;
using OsMapping.Services;
using OsMapping.UnitTests.TestData;

namespace OsMapping.UnitTests.Services;

public sealed class SheetImporterTests
{
    private const string FileName = "sheet 1.pdf";
    private const string CopyrightText = "© Crown copyright 2026";

    private static readonly byte[] PdfBytes = { 1, 2, 3 };

    private readonly IPdfSheetReader reader = A.Fake<IPdfSheetReader>();
    private readonly IGeoreferencer georeferencer = A.Fake<IGeoreferencer>();
    private readonly IScaleClassifier scaleClassifier = A.Fake<IScaleClassifier>();
    private readonly ICopyrightTextFinder copyrightTextFinder = A.Fake<ICopyrightTextFinder>();
    private readonly PdfSheetContent content = Sheet1Fixture.CreateBuilder().Build();
    private readonly PageToGridTransform transform = new PageToGridTransform(
        new AxisMapping(300000, 8.8),
        new AxisMapping(200000, 8.8));
    private readonly SheetImporter importer;

    public SheetImporterTests()
    {
        A.CallTo(() => reader.Read(PdfBytes)).Returns(content);
        A.CallTo(() => georeferencer.Georeference(content)).Returns(transform);
        A.CallTo(() => scaleClassifier.Classify(transform)).Returns(OsScale.OneTo25000);
        A.CallTo(() => copyrightTextFinder.Find(content.TextRuns)).Returns(CopyrightText);
        importer = new SheetImporter(reader, georeferencer, scaleClassifier, copyrightTextFinder);
    }

    [Fact]
    public void Import_ValidSheet_BuildsMapSheetFromCollaboratorResults()
    {
        ImportOutcome outcome = importer.Import(FileName, PdfBytes);

        Assert.True(outcome.Succeeded);
        MapSheet sheet = outcome.Sheet!;
        Assert.Equal(FileName, sheet.FileName);
        Assert.Same(PdfBytes, sheet.PdfBytes);
        Assert.Same(content, sheet.Content);
        Assert.Same(transform, sheet.Transform);
        Assert.Equal(OsScale.OneTo25000, sheet.Scale);
        Assert.Equal(CopyrightText, sheet.CopyrightText);
        Assert.NotEqual(Guid.Empty, sheet.Id);
    }

    [Fact]
    public void Import_GeoreferencingFails_ReturnsFailureWithReason()
    {
        A.CallTo(() => georeferencer.Georeference(content)).Throws(new GeoreferenceException("no labels"));

        ImportOutcome outcome = importer.Import(FileName, PdfBytes);

        AssertFailureMentioning(outcome, "no labels");
    }

    [Fact]
    public void Import_UnsupportedScale_ReturnsFailureWithReason()
    {
        A.CallTo(() => scaleClassifier.Classify(transform)).Throws(new UnsupportedScaleException("1:100,000 is not supported"));

        ImportOutcome outcome = importer.Import(FileName, PdfBytes);

        AssertFailureMentioning(outcome, "1:100,000 is not supported");
    }

    [Fact]
    public void Import_UnreadablePdf_ReturnsFailureWithReason()
    {
        A.CallTo(() => reader.Read(PdfBytes)).Throws(new InvalidOperationException("corrupt file"));

        ImportOutcome outcome = importer.Import(FileName, PdfBytes);

        AssertFailureMentioning(outcome, "corrupt file");
    }

    private static void AssertFailureMentioning(ImportOutcome outcome, string reason)
    {
        Assert.False(outcome.Succeeded);
        Assert.Null(outcome.Sheet);
        Assert.Equal(FileName, outcome.FileName);
        Assert.Contains(reason, outcome.Error);
    }
}
