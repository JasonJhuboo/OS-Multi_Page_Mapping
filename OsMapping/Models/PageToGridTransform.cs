namespace OsMapping.Models;

public sealed record PageToGridTransform(AxisMapping Easting, AxisMapping Northing)
{
    public GridRect ToGrid(PageRect pageRect)
    {
        return GridRect.FromCorners(
            Easting.ToMetres(pageRect.Left),
            Northing.ToMetres(pageRect.Bottom),
            Easting.ToMetres(pageRect.Right),
            Northing.ToMetres(pageRect.Top));
    }

    public PageRect ToPage(GridRect gridRect)
    {
        return new PageRect(
            Easting.ToPagePoints(gridRect.West),
            Northing.ToPagePoints(gridRect.South),
            Easting.ToPagePoints(gridRect.East),
            Northing.ToPagePoints(gridRect.North));
    }
}
