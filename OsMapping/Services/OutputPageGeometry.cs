using OsMapping.Models;

namespace OsMapping.Services;

internal sealed class OutputPageGeometry
{
    private readonly GridRect window;
    private readonly PrintScale scale;
    private readonly double marginPoints;

    public OutputPageGeometry(GridRect window, PrintOptions options, PrintScale scale)
    {
        this.window = window;
        this.scale = scale;
        marginPoints = options.MarginMillimetres * PrintScale.PointsPerMillimetre;
        PaperWidthPoints = options.PaperWidthMillimetres * PrintScale.PointsPerMillimetre;
        PaperHeightPoints = options.PaperHeightMillimetres * PrintScale.PointsPerMillimetre;
        MapArea = new PageRect(marginPoints, marginPoints, PaperWidthPoints - marginPoints, PaperHeightPoints - marginPoints);
    }

    public double PaperWidthPoints { get; }

    public double PaperHeightPoints { get; }

    public PageRect MapArea { get; }

    public PageRect ToOutputPage(GridRect area)
    {
        return new PageRect(
            EastingToOutputX(area.West),
            NorthingToOutputY(area.South),
            EastingToOutputX(area.East),
            NorthingToOutputY(area.North));
    }

    public AffinePlacement PlacementFor(PageToGridTransform sourceTransform)
    {
        return new AffinePlacement(
            sourceTransform.Easting.MetresPerPoint * scale.PointsPerMetreEasting,
            sourceTransform.Northing.MetresPerPoint * scale.PointsPerMetreNorthing,
            EastingToOutputX(sourceTransform.Easting.MetresAtPageZero),
            NorthingToOutputY(sourceTransform.Northing.MetresAtPageZero));
    }

    private double EastingToOutputX(double easting)
    {
        return marginPoints + ((easting - window.West) * scale.PointsPerMetreEasting);
    }

    private double NorthingToOutputY(double northing)
    {
        return marginPoints + ((northing - window.South) * scale.PointsPerMetreNorthing);
    }
}
