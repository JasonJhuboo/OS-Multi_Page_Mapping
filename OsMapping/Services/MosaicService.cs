using OsMapping.Models;

namespace OsMapping.Services;

public sealed class MosaicService : IMosaicService
{
    private const double SideOverlapFraction = 0.5;
    private const double DuplicateOverlapFraction = 0.9;

    private readonly object gate = new object();
    private readonly List<MapSheet> sheets = new List<MapSheet>();

    public IReadOnlyList<MapSheet> Sheets
    {
        get
        {
            lock (gate)
            {
                return sheets.ToList();
            }
        }
    }

    public OsScale? SessionScale
    {
        get
        {
            lock (gate)
            {
                return sheets.Count == 0 ? null : sheets[0].Scale;
            }
        }
    }

    public PrintScale? SessionPrintScale
    {
        get
        {
            lock (gate)
            {
                return AveragePrintScale();
            }
        }
    }

    public GridRect? Extent
    {
        get
        {
            lock (gate)
            {
                return CombinedExtent();
            }
        }
    }

    public ImportOutcome Add(MapSheet sheet)
    {
        lock (gate)
        {
            bool scaleDiffers = sheets.Count > 0 && sheets[0].Scale != sheet.Scale;
            if (scaleDiffers)
            {
                return ImportOutcome.Failure(
                    sheet.FileName,
                    $"This sheet is {ScaleText.Format(sheet.Scale)}; the loaded sheets are {ScaleText.Format(sheets[0].Scale)}. All sheets must be the same scale.");
            }

            MapSheet? duplicate = FindSheetCoveringSameArea(sheet);
            if (duplicate is not null)
            {
                return ImportOutcome.Failure(sheet.FileName, $"This sheet covers the same area as {duplicate.FileName}, which is already loaded.");
            }

            sheets.Add(sheet);
            return ImportOutcome.Success(sheet);
        }
    }

    public void Remove(Guid sheetId)
    {
        lock (gate)
        {
            sheets.RemoveAll(sheet => sheet.Id == sheetId);
        }
    }

    public void Clear()
    {
        lock (gate)
        {
            sheets.Clear();
        }
    }

    public MapSheet? Find(Guid sheetId)
    {
        lock (gate)
        {
            return sheets.Find(sheet => sheet.Id == sheetId);
        }
    }

    public IReadOnlyList<SheetRegion> GetSheetRegions()
    {
        lock (gate)
        {
            List<SheetRegion> regions = new List<SheetRegion>();
            foreach (MapSheet sheet in sheets)
            {
                regions.Add(new SheetRegion(sheet, FindOwnedArea(sheet)));
            }

            return regions;
        }
    }

    private MapSheet? FindSheetCoveringSameArea(MapSheet candidate)
    {
        GridRect candidateExtent = candidate.Extent;
        foreach (MapSheet loaded in sheets)
        {
            GridRect overlap = loaded.Extent.Intersect(candidateExtent);
            if (overlap.IsEmpty)
            {
                continue;
            }

            double overlapArea = overlap.Width * overlap.Height;
            double smallerArea = Math.Min(AreaOf(loaded.Extent), AreaOf(candidateExtent));
            if (overlapArea >= DuplicateOverlapFraction * smallerArea)
            {
                return loaded;
            }
        }

        return null;
    }

    private static double AreaOf(GridRect rect)
    {
        return rect.Width * rect.Height;
    }

    private GridRect FindOwnedArea(MapSheet sheet)
    {
        GridRect owned = sheet.MapAreaInsideFrameLine;
        foreach (MapSheet neighbour in sheets)
        {
            if (neighbour.Id == sheet.Id)
            {
                continue;
            }

            owned = CutAtMidlineOfSideOverlap(owned, sheet.Extent, neighbour.Extent);
        }

        return owned;
    }

    private static GridRect CutAtMidlineOfSideOverlap(GridRect owned, GridRect sheetExtent, GridRect neighbourExtent)
    {
        GridRect overlap = sheetExtent.Intersect(neighbourExtent);
        if (overlap.IsEmpty)
        {
            return owned;
        }

        bool neighbourIsBesideSheet = overlap.Height >= SideOverlapFraction * Math.Min(sheetExtent.Height, neighbourExtent.Height);
        bool neighbourIsAboveOrBelowSheet = overlap.Width >= SideOverlapFraction * Math.Min(sheetExtent.Width, neighbourExtent.Width);

        if (neighbourIsBesideSheet && !neighbourIsAboveOrBelowSheet)
        {
            return CutEastOrWest(owned, sheetExtent, neighbourExtent, overlap.CentreEasting);
        }

        if (neighbourIsAboveOrBelowSheet && !neighbourIsBesideSheet)
        {
            return CutNorthOrSouth(owned, sheetExtent, neighbourExtent, overlap.CentreNorthing);
        }

        return owned;
    }

    private static GridRect CutEastOrWest(GridRect owned, GridRect sheetExtent, GridRect neighbourExtent, double midline)
    {
        bool neighbourIsToTheEast = neighbourExtent.CentreEasting > sheetExtent.CentreEasting;
        if (neighbourIsToTheEast)
        {
            return owned with { East = Math.Min(owned.East, midline) };
        }

        return owned with { West = Math.Max(owned.West, midline) };
    }

    private static GridRect CutNorthOrSouth(GridRect owned, GridRect sheetExtent, GridRect neighbourExtent, double midline)
    {
        bool neighbourIsToTheNorth = neighbourExtent.CentreNorthing > sheetExtent.CentreNorthing;
        if (neighbourIsToTheNorth)
        {
            return owned with { North = Math.Min(owned.North, midline) };
        }

        return owned with { South = Math.Max(owned.South, midline) };
    }

    private PrintScale? AveragePrintScale()
    {
        if (sheets.Count == 0)
        {
            return null;
        }

        double eastingTotal = 0;
        double northingTotal = 0;
        foreach (MapSheet sheet in sheets)
        {
            eastingTotal += sheet.PrintScale.PointsPerMetreEasting;
            northingTotal += sheet.PrintScale.PointsPerMetreNorthing;
        }

        return new PrintScale(eastingTotal / sheets.Count, northingTotal / sheets.Count);
    }

    private GridRect? CombinedExtent()
    {
        if (sheets.Count == 0)
        {
            return null;
        }

        GridRect combined = sheets[0].Extent;
        foreach (MapSheet sheet in sheets)
        {
            GridRect extent = sheet.Extent;
            combined = new GridRect(
                Math.Min(combined.West, extent.West),
                Math.Min(combined.South, extent.South),
                Math.Max(combined.East, extent.East),
                Math.Max(combined.North, extent.North));
        }

        return combined;
    }
}
