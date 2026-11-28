using OsMapping.Models;

namespace OsMapping.Services;

public sealed class CoverageFitter : ICoverageFitter
{
    private const double FullyCoveredFraction = 0.999;

    public PageLayout KeepInsideCoverage(PageLayout layout, GridRect selection, GridRect coverage)
    {
        if (layout.Pages.Count == 0)
        {
            return layout;
        }

        GridRect grid = BoundsOf(layout.Pages);
        double eastingShift = ShiftToFitInside(grid.West, grid.East, coverage.West, coverage.East, selection.West, selection.East);
        double northingShift = ShiftToFitInside(grid.South, grid.North, coverage.South, coverage.North, selection.South, selection.North);

        List<PageWindow> shiftedPages = new List<PageWindow>(layout.Pages.Count);
        foreach (PageWindow page in layout.Pages)
        {
            GridRect area = page.Area;
            GridRect shiftedArea = new GridRect(
                area.West + eastingShift,
                area.South + northingShift,
                area.East + eastingShift,
                area.North + northingShift);
            shiftedPages.Add(page with { Area = shiftedArea });
        }

        return layout with { Pages = shiftedPages };
    }

    public int CountPagesWithBlankAreas(PageLayout layout, IReadOnlyList<SheetRegion> regions)
    {
        int count = 0;
        foreach (PageWindow page in layout.EnabledPages)
        {
            if (CoveredFraction(page.Area, regions) < FullyCoveredFraction)
            {
                count++;
            }
        }

        return count;
    }

    private static double ShiftToFitInside(
        double gridLow, double gridHigh, double coverageLow, double coverageHigh, double selectionLow, double selectionHigh)
    {
        double gridSize = gridHigh - gridLow;
        double coverageSize = coverageHigh - coverageLow;
        if (gridSize > coverageSize)
        {
            return 0;
        }

        double wantedShift = 0;
        if (gridLow < coverageLow)
        {
            wantedShift = coverageLow - gridLow;
        }
        else if (gridHigh > coverageHigh)
        {
            wantedShift = coverageHigh - gridHigh;
        }

        double largestShiftKeepingSelectionCovered = selectionLow - gridLow;
        double smallestShiftKeepingSelectionCovered = selectionHigh - gridHigh;
        return Math.Clamp(wantedShift, smallestShiftKeepingSelectionCovered, largestShiftKeepingSelectionCovered);
    }

    private static double CoveredFraction(GridRect pageArea, IReadOnlyList<SheetRegion> regions)
    {
        double coveredArea = 0;
        foreach (SheetRegion region in regions)
        {
            GridRect overlap = pageArea.Intersect(region.OwnedArea);
            if (!overlap.IsEmpty)
            {
                coveredArea += overlap.Width * overlap.Height;
            }
        }

        return coveredArea / (pageArea.Width * pageArea.Height);
    }

    private static GridRect BoundsOf(IReadOnlyList<PageWindow> pages)
    {
        GridRect bounds = pages[0].Area;
        foreach (PageWindow page in pages)
        {
            bounds = new GridRect(
                Math.Min(bounds.West, page.Area.West),
                Math.Min(bounds.South, page.Area.South),
                Math.Max(bounds.East, page.Area.East),
                Math.Max(bounds.North, page.Area.North));
        }

        return bounds;
    }
}
