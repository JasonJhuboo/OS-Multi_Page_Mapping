namespace OsMapping.Services;

public sealed record LeastSquaresLine(double Intercept, double Slope, double LargestResidual)
{
    public static LeastSquaresLine Fit(IReadOnlyList<LabelSample> samples)
    {
        double meanPosition = 0;
        double meanMetres = 0;
        foreach (LabelSample sample in samples)
        {
            meanPosition += sample.PagePosition;
            meanMetres += sample.Metres;
        }

        meanPosition /= samples.Count;
        meanMetres /= samples.Count;

        double covariance = 0;
        double positionVariance = 0;
        foreach (LabelSample sample in samples)
        {
            double positionOffset = sample.PagePosition - meanPosition;
            covariance += positionOffset * (sample.Metres - meanMetres);
            positionVariance += positionOffset * positionOffset;
        }

        double slope = covariance / positionVariance;
        double intercept = meanMetres - (slope * meanPosition);
        double largestResidual = 0;
        foreach (LabelSample sample in samples)
        {
            double predicted = intercept + (slope * sample.PagePosition);
            largestResidual = Math.Max(largestResidual, Math.Abs(sample.Metres - predicted));
        }

        return new LeastSquaresLine(intercept, slope, largestResidual);
    }
}
