using OsMapping.Models;
using OsMapping.Services;

namespace OsMapping.UnitTests.Services;

public sealed class ScaleClassifierTests
{
    private readonly ScaleClassifier classifier = new ScaleClassifier();

    [Theory]
    [InlineData(OsScale.OneTo10000)]
    [InlineData(OsScale.OneTo12500)]
    [InlineData(OsScale.OneTo25000)]
    [InlineData(OsScale.OneTo40000)]
    [InlineData(OsScale.OneTo50000)]
    public void Classify_ExactSupportedScale_ReturnsThatScale(OsScale scale)
    {
        PageToGridTransform transform = TransformAtScale((double)scale);

        OsScale classified = classifier.Classify(transform);

        Assert.Equal(scale, classified);
    }

    [Theory]
    [InlineData(0.96)]
    [InlineData(1.04)]
    public void Classify_WithinFourPercentOf25000_ReturnsOneTo25000(double factor)
    {
        PageToGridTransform transform = TransformAtScale(25000 * factor);

        OsScale classified = classifier.Classify(transform);

        Assert.Equal(OsScale.OneTo25000, classified);
    }

    [Theory]
    [InlineData(25000 * 0.94)]
    [InlineData(25000 * 1.06)]
    [InlineData(100000)]
    public void Classify_UnsupportedScale_ThrowsUnsupportedScaleException(double denominator)
    {
        PageToGridTransform transform = TransformAtScale(denominator);

        Assert.Throws<UnsupportedScaleException>(() => classifier.Classify(transform));
    }

    private static PageToGridTransform TransformAtScale(double denominator)
    {
        double groundMetresPerPaperMillimetre = denominator / 1000;
        double metresPerPoint = groundMetresPerPaperMillimetre / PrintScale.PointsPerMillimetre;
        return new PageToGridTransform(
            new AxisMapping(300000, metresPerPoint),
            new AxisMapping(200000, metresPerPoint));
    }
}
