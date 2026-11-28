using OsMapping.Services;

namespace OsMapping.UnitTests.Services;

public sealed class LeastSquaresLineTests
{
    private const int Precision = 9;

    [Fact]
    public void Fit_SamplesOnAStraightLine_ReturnsThatLineWithNoResidual()
    {
        List<LabelSample> samples = new List<LabelSample>
        {
            new LabelSample(0, 100),
            new LabelSample(10, 120),
            new LabelSample(20, 140),
        };

        LeastSquaresLine line = LeastSquaresLine.Fit(samples);

        Assert.Equal(100, line.Intercept, Precision);
        Assert.Equal(2, line.Slope, Precision);
        Assert.Equal(0, line.LargestResidual, Precision);
    }

    [Fact]
    public void Fit_OneSampleOffTheLine_ReportsItsResidual()
    {
        List<LabelSample> samples = new List<LabelSample>
        {
            new LabelSample(0, 0),
            new LabelSample(10, 13),
            new LabelSample(20, 20),
        };

        LeastSquaresLine line = LeastSquaresLine.Fit(samples);

        Assert.Equal(1, line.Slope, Precision);
        Assert.Equal(2, line.LargestResidual, Precision);
    }
}
