using OsMapping.Models;

namespace OsMapping.Pdf;

public interface IPdfSheetReader
{
    PdfSheetContent Read(byte[] pdfBytes);
}
