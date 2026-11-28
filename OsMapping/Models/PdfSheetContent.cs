namespace OsMapping.Models;

public sealed record PdfSheetContent(
    double PageWidth,
    double PageHeight,
    PageRect MapFrame,
    IReadOnlyList<TextRun> TextRuns,
    byte[] MapImageJpeg);
