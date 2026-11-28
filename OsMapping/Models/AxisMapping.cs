namespace OsMapping.Models;

public sealed record AxisMapping(double MetresAtPageZero, double MetresPerPoint)
{
    public double ToMetres(double pagePoints)
    {
        return MetresAtPageZero + (pagePoints * MetresPerPoint);
    }

    public double ToPagePoints(double metres)
    {
        return (metres - MetresAtPageZero) / MetresPerPoint;
    }

    public double PointsPerMetre => 1 / MetresPerPoint;
}
