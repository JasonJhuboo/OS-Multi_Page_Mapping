using OsMapping.Models;

namespace OsMapping.Pdf;

public interface IPdfDocumentBuilder : IDisposable
{
    int ImportSourcePage(byte[] pdfBytes);

    void AddPage(double widthPoints, double heightPoints);

    void DrawSourcePage(int sourcePageHandle, PageRect clipArea, AffinePlacement placement);

    void DrawTextStrip(string text, PageRect area);

    byte[] Save();
}
