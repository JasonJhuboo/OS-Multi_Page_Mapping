namespace OsMapping.Models;

public sealed record PrintOptions(PageOrientation Orientation, double MarginMillimetres, double OverlapMillimetres)
{
    public const double A4ShortSideMillimetres = 210;
    public const double A4LongSideMillimetres = 297;
    public const double MinimumMarginMillimetres = 0;
    public const double MaximumMarginMillimetres = 20;
    public const double DefaultMarginMillimetres = 5;
    public const double MinimumOverlapMillimetres = 0;
    public const double MaximumOverlapMillimetres = 20;
    public const double DefaultOverlapMillimetres = 10;

    public static PrintOptions Default => new PrintOptions(PageOrientation.Portrait, DefaultMarginMillimetres, DefaultOverlapMillimetres);

    public double PaperWidthMillimetres => Orientation == PageOrientation.Portrait ? A4ShortSideMillimetres : A4LongSideMillimetres;

    public double PaperHeightMillimetres => Orientation == PageOrientation.Portrait ? A4LongSideMillimetres : A4ShortSideMillimetres;

    public double UsableWidthMillimetres => PaperWidthMillimetres - (2 * MarginMillimetres);

    public double UsableHeightMillimetres => PaperHeightMillimetres - (2 * MarginMillimetres);

    public PrintOptions WithOrientation(PageOrientation orientation)
    {
        return this with { Orientation = orientation };
    }
}
