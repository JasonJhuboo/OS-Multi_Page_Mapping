namespace OsMapping.Models;

public sealed record MapSheet(
    Guid Id,
    string FileName,
    byte[] PdfBytes,
    PdfSheetContent Content,
    PageToGridTransform Transform,
    OsScale Scale,
    string CopyrightText)
{
    private const double FrameLineAllowancePoints = 1.5;

    public GridRect Extent => Transform.ToGrid(Content.MapFrame);

    public GridRect MapAreaInsideFrameLine => Transform.ToGrid(Content.MapFrame.Inset(FrameLineAllowancePoints));

    public PrintScale PrintScale => new PrintScale(Transform.Easting.PointsPerMetre, Transform.Northing.PointsPerMetre);
}
