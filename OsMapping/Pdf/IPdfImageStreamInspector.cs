namespace OsMapping.Pdf;

public interface IPdfImageStreamInspector
{
    IReadOnlySet<string> GetImageStreamHashes(byte[] pdfBytes);
}
