using OsMapping.Models;

namespace OsMapping.Services;

public interface IGeoreferencer
{
    PageToGridTransform Georeference(PdfSheetContent content);
}
