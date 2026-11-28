using OsMapping.Models;

namespace OsMapping.Pdf;

public interface IPdfDocumentBuilder : IDisposable
{
    int ImportSourcePage(byte[] pdfBytes);

    void AddPage(double widthPoints, double heightPoints);

    void DrawSourcePage(int sourcePageHandle, PageRect clipArea, AffinePlacement placement);

    void DrawTextStrip(string text, PageRect area);

    void DrawLine(double fromX, double fromY, double toX, double toY);

    void DrawRectangleOutline(PageRect area);

    void DrawText(string text, double leftX, double baselineY, double fontSize);

    byte[] Save();
}
