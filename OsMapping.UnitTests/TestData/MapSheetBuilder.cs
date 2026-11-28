using OsMapping.Models;

namespace OsMapping.UnitTests.TestData;

public sealed class MapSheetBuilder
{
    public const double OneTo25000MetresPerPoint = 25000.0 / 1000 / PrintScale.PointsPerMillimetre;
    public const double FrameOffsetPoints = 28;

    private GridRect extent = new GridRect(300000, 200000, 310000, 210000);
    private OsScale scale = OsScale.OneTo25000;
    private string copyrightText = "© Crown copyright 2026";
    private string fileName = "sheet.pdf";

    public MapSheetBuilder Covering(GridRect frameExtent)
    {
        extent = frameExtent;
        return this;
    }

    public MapSheetBuilder WithScale(OsScale osScale)
    {
        scale = osScale;
        return this;
    }

    public MapSheetBuilder WithCopyright(string text)
    {
        copyrightText = text;
        return this;
    }

    public MapSheetBuilder WithFileName(string name)
    {
        fileName = name;
        return this;
    }

    public MapSheet Build()
    {
        double frameWidthPoints = extent.Width / OneTo25000MetresPerPoint;
        double frameHeightPoints = extent.Height / OneTo25000MetresPerPoint;
        PageRect frame = new PageRect(
            FrameOffsetPoints,
            FrameOffsetPoints,
            FrameOffsetPoints + frameWidthPoints,
            FrameOffsetPoints + frameHeightPoints);
        PdfSheetContent content = new PdfSheetContentBuilder()
            .WithPageSize(frame.Right + FrameOffsetPoints, frame.Top + FrameOffsetPoints)
            .WithFrame(frame)
            .Build();
        double offsetMetres = FrameOffsetPoints * OneTo25000MetresPerPoint;
        PageToGridTransform transform = new PageToGridTransform(
            new AxisMapping(extent.West - offsetMetres, OneTo25000MetresPerPoint),
            new AxisMapping(extent.South - offsetMetres, OneTo25000MetresPerPoint));
        byte[] pdfBytes = Guid.NewGuid().ToByteArray();
        return new MapSheet(Guid.NewGuid(), fileName, pdfBytes, content, transform, scale, copyrightText);
    }
}
