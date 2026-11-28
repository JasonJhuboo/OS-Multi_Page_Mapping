using OsMapping.Models;

namespace OsMapping.Services;

public interface IPdfExporter
{
    byte[] Export(IReadOnlyList<SheetRegion> regions, PageLayout layout);
}
