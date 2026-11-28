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
    public GridRect Extent => Transform.ToGrid(Content.MapFrame);

    public PrintScale PrintScale => new PrintScale(Transform.Easting.PointsPerMetre, Transform.Northing.PointsPerMetre);
}
