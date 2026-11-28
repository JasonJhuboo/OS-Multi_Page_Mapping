using OsMapping.Models;

namespace OsMapping.Services;

public interface ISheetImporter
{
    ImportOutcome Import(string fileName, byte[] pdfBytes);
}
