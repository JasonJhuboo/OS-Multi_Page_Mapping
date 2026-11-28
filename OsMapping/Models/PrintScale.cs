namespace OsMapping.Models;

public sealed record PrintScale(double PointsPerMetreEasting, double PointsPerMetreNorthing)
{
    public const double PointsPerMillimetre = 72.0 / 25.4;

    public double MillimetresPerMetreEasting => PointsPerMetreEasting / PointsPerMillimetre;

    public double MillimetresPerMetreNorthing => PointsPerMetreNorthing / PointsPerMillimetre;
}
