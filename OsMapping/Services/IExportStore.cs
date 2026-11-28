namespace OsMapping.Services;

public interface IExportStore
{
    Guid Store(byte[] pdfBytes);

    byte[]? Find(Guid exportId);
}
