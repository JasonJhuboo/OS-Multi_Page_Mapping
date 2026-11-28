using OsMapping.Models;

namespace OsMapping.Services;

public sealed class PageLayoutService : IPageLayoutService
{
    private const double RelativeTolerance = 1e-9;

    public PageLayout Layout(GridRect selection, PrintOptions options, PrintScale scale)
    {
        ValidateSelection(selection);
        ValidateOptions(options);

        double windowWidth = options.UsableWidthMillimetres / scale.MillimetresPerMetreEasting;
        double windowHeight = options.UsableHeightMillimetres / scale.MillimetresPerMetreNorthing;
        double overlapEasting = options.OverlapMillimetres / scale.MillimetresPerMetreEasting;
        double overlapNorthing = options.OverlapMillimetres / scale.MillimetresPerMetreNorthing;
        double stepEasting = windowWidth - overlapEasting;
        double stepNorthing = windowHeight - overlapNorthing;

        int columns = CountPagesAlongAxis(selection.Width, overlapEasting, stepEasting);
        int rows = CountPagesAlongAxis(selection.Height, overlapNorthing, stepNorthing);

        double firstWest = selection.CentreEasting - (TotalSpan(columns, stepEasting, overlapEasting) / 2);
        double firstNorth = selection.CentreNorthing + (TotalSpan(rows, stepNorthing, overlapNorthing) / 2);

        List<PageWindow> pages = new List<PageWindow>(rows * columns);
        for (int row = 0; row < rows; row++)
        {
            double north = firstNorth - (row * stepNorthing);
            for (int column = 0; column < columns; column++)
            {
                double west = firstWest + (column * stepEasting);
                GridRect area = new GridRect(west, north - windowHeight, west + windowWidth, north);
                pages.Add(new PageWindow(row, column, area, true));
            }
        }

        return new PageLayout(pages, rows, columns, options, scale);
    }

    private static int CountPagesAlongAxis(double selectionLength, double overlap, double step)
    {
        double exactPageCount = (selectionLength - overlap) / step;
        double tolerance = RelativeTolerance * Math.Max(1, Math.Abs(exactPageCount));
        int pageCount = (int)Math.Ceiling(exactPageCount - tolerance);
        return Math.Max(1, pageCount);
    }

    private static double TotalSpan(int pageCount, double step, double overlap)
    {
        return (pageCount * step) + overlap;
    }

    private static void ValidateSelection(GridRect selection)
    {
        if (selection.IsEmpty)
        {
            throw new ArgumentException("The selection must have a positive width and height.", nameof(selection));
        }
    }

    private static void ValidateOptions(PrintOptions options)
    {
        if (options.MarginMillimetres < PrintOptions.MinimumMarginMillimetres
            || options.MarginMillimetres > PrintOptions.MaximumMarginMillimetres)
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                options.MarginMillimetres,
                $"The margin must be between {PrintOptions.MinimumMarginMillimetres} and {PrintOptions.MaximumMarginMillimetres} mm.");
        }

        if (options.OverlapMillimetres < PrintOptions.MinimumOverlapMillimetres
            || options.OverlapMillimetres > PrintOptions.MaximumOverlapMillimetres)
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                options.OverlapMillimetres,
                $"The overlap must be between {PrintOptions.MinimumOverlapMillimetres} and {PrintOptions.MaximumOverlapMillimetres} mm.");
        }
    }
}
