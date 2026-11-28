using System.Collections.Concurrent;

namespace OsMapping.Services;

public sealed class ExportStore : IExportStore
{
    private const int MaximumStoredExports = 10;

    private readonly ConcurrentDictionary<Guid, byte[]> exports = new ConcurrentDictionary<Guid, byte[]>();
    private readonly ConcurrentQueue<Guid> storageOrder = new ConcurrentQueue<Guid>();

    public Guid Store(byte[] pdfBytes)
    {
        Guid exportId = Guid.NewGuid();
        exports[exportId] = pdfBytes;
        storageOrder.Enqueue(exportId);
        DiscardOldestExportsBeyondLimit();
        return exportId;
    }

    public byte[]? Find(Guid exportId)
    {
        return exports.TryGetValue(exportId, out byte[]? pdfBytes) ? pdfBytes : null;
    }

    private void DiscardOldestExportsBeyondLimit()
    {
        while (storageOrder.Count > MaximumStoredExports && storageOrder.TryDequeue(out Guid oldestId))
        {
            exports.TryRemove(oldestId, out _);
        }
    }
}
