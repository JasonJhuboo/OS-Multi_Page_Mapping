using OsMapping.Models;

namespace OsMapping.Services;

public interface ICoverageFitter
{
    PageLayout KeepInsideCoverage(PageLayout layout, GridRect selection, GridRect coverage);

    int CountPagesWithBlankAreas(PageLayout layout, IReadOnlyList<SheetRegion> regions);
}
