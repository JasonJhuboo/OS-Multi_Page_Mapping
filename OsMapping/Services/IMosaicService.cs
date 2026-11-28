using OsMapping.Models;

namespace OsMapping.Services;

public interface IMosaicService
{
    IReadOnlyList<MapSheet> Sheets { get; }

    OsScale? SessionScale { get; }

    PrintScale? SessionPrintScale { get; }

    GridRect? Extent { get; }

    ImportOutcome Add(MapSheet sheet);

    void Remove(Guid sheetId);

    void Clear();

    MapSheet? Find(Guid sheetId);

    IReadOnlyList<SheetRegion> GetSheetRegions();
}
