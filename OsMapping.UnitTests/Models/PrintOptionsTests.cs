using OsMapping.Models;

namespace OsMapping.UnitTests.Models;

public sealed class PrintOptionsTests
{
    [Fact]
    public void UsableSize_Portrait_IsA4LessTwoMargins()
    {
        PrintOptions options = new PrintOptions(PageOrientation.Portrait, 5, 10);

        Assert.Equal(200, options.UsableWidthMillimetres);
        Assert.Equal(287, options.UsableHeightMillimetres);
    }

    [Fact]
    public void UsableSize_Landscape_SwapsWidthAndHeight()
    {
        PrintOptions options = new PrintOptions(PageOrientation.Landscape, 5, 10);

        Assert.Equal(287, options.UsableWidthMillimetres);
        Assert.Equal(200, options.UsableHeightMillimetres);
    }
}
