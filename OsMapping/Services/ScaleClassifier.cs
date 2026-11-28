using OsMapping.Models;

namespace OsMapping.Services;

public sealed class ScaleClassifier : IScaleClassifier
{
    private const double AllowedRelativeDifference = 0.05;
    private const double MillimetresPerMetre = 1000;

    public OsScale Classify(PageToGridTransform transform)
    {
        double measuredDenominator = MeasureScaleDenominator(transform);
        OsScale nearest = FindNearestSupportedScale(measuredDenominator);
        double relativeDifference = Math.Abs(measuredDenominator - (double)nearest) / (double)nearest;
        if (relativeDifference > AllowedRelativeDifference)
        {
            throw new UnsupportedScaleException(
                $"Measured scale 1:{measuredDenominator:N0} is not a supported OS scale (1:10,000, 1:12,500, 1:25,000, 1:40,000 or 1:50,000).");
        }

        return nearest;
    }

    private static double MeasureScaleDenominator(PageToGridTransform transform)
    {
        double averagePointsPerMetre = (transform.Easting.PointsPerMetre + transform.Northing.PointsPerMetre) / 2;
        double paperMillimetresPerGroundMetre = averagePointsPerMetre / PrintScale.PointsPerMillimetre;
        return MillimetresPerMetre / paperMillimetresPerGroundMetre;
    }

    private static OsScale FindNearestSupportedScale(double measuredDenominator)
    {
        OsScale nearest = OsScale.OneTo25000;
        double smallestDifference = double.MaxValue;
        foreach (OsScale candidate in Enum.GetValues<OsScale>())
        {
            double difference = Math.Abs(measuredDenominator - (double)candidate);
            if (difference < smallestDifference)
            {
                nearest = candidate;
                smallestDifference = difference;
            }
        }

        return nearest;
    }
}
