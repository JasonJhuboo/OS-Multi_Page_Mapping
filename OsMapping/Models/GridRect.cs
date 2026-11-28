namespace OsMapping.Models;

public sealed record GridRect(double West, double South, double East, double North)
{
    public double Width => East - West;

    public double Height => North - South;

    public double CentreEasting => (West + East) / 2;

    public double CentreNorthing => (South + North) / 2;

    public bool IsEmpty => Width <= 0 || Height <= 0;

    public GridRect Intersect(GridRect other)
    {
        GridRect overlap = new GridRect(
            Math.Max(West, other.West),
            Math.Max(South, other.South),
            Math.Min(East, other.East),
            Math.Min(North, other.North));
        return overlap;
    }

    public bool Overlaps(GridRect other)
    {
        return !Intersect(other).IsEmpty;
    }

    public bool Contains(GridRect other)
    {
        return other.West >= West && other.East <= East && other.South >= South && other.North <= North;
    }

    public GridRect ExpandToMultipleOf(double step)
    {
        return new GridRect(
            Math.Floor(West / step) * step,
            Math.Floor(South / step) * step,
            Math.Ceiling(East / step) * step,
            Math.Ceiling(North / step) * step);
    }

    public static GridRect FromCorners(double easting1, double northing1, double easting2, double northing2)
    {
        return new GridRect(
            Math.Min(easting1, easting2),
            Math.Min(northing1, northing2),
            Math.Max(easting1, easting2),
            Math.Max(northing1, northing2));
    }
}
