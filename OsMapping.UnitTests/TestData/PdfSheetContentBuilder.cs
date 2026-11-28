using OsMapping.Models;

namespace OsMapping.UnitTests.TestData;

public sealed class PdfSheetContentBuilder
{
    public const double A4WidthPoints = 595.28;
    public const double A4HeightPoints = 841.89;

    private readonly List<TextRun> runs = new List<TextRun>();
    private PageRect frame = new PageRect(28, 28, 567.28, 813.89);
    private double pageWidth = A4WidthPoints;
    private double pageHeight = A4HeightPoints;

    public PdfSheetContentBuilder WithPageSize(double width, double height)
    {
        pageWidth = width;
        pageHeight = height;
        return this;
    }

    public PdfSheetContentBuilder WithFrame(PageRect mapFrame)
    {
        frame = mapFrame;
        return this;
    }

    public PdfSheetContentBuilder WithRun(string text, double left, double bottom, double right, double top)
    {
        runs.Add(new TextRun(text, new PageRect(left, bottom, right, top)));
        return this;
    }

    public PdfSheetContentBuilder Without(string text)
    {
        runs.RemoveAll(run => run.Text == text);
        return this;
    }

    public PdfSheetContent Build()
    {
        return new PdfSheetContent(pageWidth, pageHeight, frame, new List<TextRun>(runs), Array.Empty<byte>());
    }
}
