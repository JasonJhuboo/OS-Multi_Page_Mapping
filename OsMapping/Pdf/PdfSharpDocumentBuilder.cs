using OsMapping.Models;
using PdfSharp.Drawing;
using PdfSharp.Pdf;

namespace OsMapping.Pdf;

public sealed class PdfSharpDocumentBuilder : IPdfDocumentBuilder
{
    private const string TextFontFamily = "Arial";
    private const double TextFontSize = 5;
    private const double TextPadding = 1;

    private static readonly XPen OutlinePen = new XPen(XColors.Black, 0.5);

    private readonly PdfDocument document = new PdfDocument();
    private readonly List<XPdfForm> sourcePages = new List<XPdfForm>();
    private readonly List<MemoryStream> sourceStreams = new List<MemoryStream>();
    private XGraphics? currentGraphics;
    private double currentPageHeight;

    public PdfSharpDocumentBuilder()
    {
        document.ViewerPreferences.Elements.SetName("/PrintScaling", "/None");
    }

    public int ImportSourcePage(byte[] pdfBytes)
    {
        MemoryStream stream = new MemoryStream(pdfBytes, writable: false);
        sourceStreams.Add(stream);
        sourcePages.Add(XPdfForm.FromStream(stream));
        return sourcePages.Count - 1;
    }

    public void AddPage(double widthPoints, double heightPoints)
    {
        currentGraphics?.Dispose();
        PdfPage page = document.AddPage();
        page.Width = XUnit.FromPoint(widthPoints);
        page.Height = XUnit.FromPoint(heightPoints);
        currentPageHeight = heightPoints;
        currentGraphics = XGraphics.FromPdfPage(page);
    }

    public void DrawSourcePage(int sourcePageHandle, PageRect clipArea, AffinePlacement placement)
    {
        XGraphics graphics = RequireCurrentPage();
        XPdfForm sourcePage = sourcePages[sourcePageHandle];
        double drawnWidth = sourcePage.PointWidth * placement.ScaleX;
        double drawnHeight = sourcePage.PointHeight * placement.ScaleY;
        PageRect drawnArea = new PageRect(
            placement.OffsetX,
            placement.OffsetY,
            placement.OffsetX + drawnWidth,
            placement.OffsetY + drawnHeight);

        XGraphicsState state = graphics.Save();
        graphics.IntersectClip(ToTopLeftOrigin(clipArea));
        graphics.DrawImage(sourcePage, ToTopLeftOrigin(drawnArea));
        graphics.Restore(state);
    }

    public void DrawTextStrip(string text, PageRect area)
    {
        XGraphics graphics = RequireCurrentPage();
        XFont font = new XFont(TextFontFamily, TextFontSize);
        XSize textSize = graphics.MeasureString(text, font);
        PageRect background = new PageRect(
            area.Left,
            area.Bottom,
            area.Left + textSize.Width + (2 * TextPadding),
            area.Bottom + textSize.Height + (2 * TextPadding));
        XRect backgroundRect = ToTopLeftOrigin(background);

        graphics.DrawRectangle(XBrushes.White, backgroundRect);
        graphics.DrawString(
            text,
            font,
            XBrushes.Black,
            new XRect(backgroundRect.X + TextPadding, backgroundRect.Y + TextPadding, textSize.Width, textSize.Height),
            XStringFormats.TopLeft);
    }

    public void DrawLine(double fromX, double fromY, double toX, double toY)
    {
        XGraphics graphics = RequireCurrentPage();
        graphics.DrawLine(OutlinePen, fromX, currentPageHeight - fromY, toX, currentPageHeight - toY);
    }

    public void DrawRectangleOutline(PageRect area)
    {
        XGraphics graphics = RequireCurrentPage();
        graphics.DrawRectangle(OutlinePen, ToTopLeftOrigin(area));
    }

    public void DrawText(string text, double leftX, double baselineY, double fontSize)
    {
        XGraphics graphics = RequireCurrentPage();
        XFont font = new XFont(TextFontFamily, fontSize);
        graphics.DrawString(text, font, XBrushes.Black, leftX, currentPageHeight - baselineY, XStringFormats.BaseLineLeft);
    }

    public byte[] Save()
    {
        currentGraphics?.Dispose();
        currentGraphics = null;
        using MemoryStream output = new MemoryStream();
        document.Save(output, closeStream: false);
        return output.ToArray();
    }

    public void Dispose()
    {
        currentGraphics?.Dispose();
        foreach (XPdfForm sourcePage in sourcePages)
        {
            sourcePage.Dispose();
        }

        foreach (MemoryStream stream in sourceStreams)
        {
            stream.Dispose();
        }

        document.Dispose();
    }

    private XGraphics RequireCurrentPage()
    {
        return currentGraphics ?? throw new InvalidOperationException("Add a page before drawing.");
    }

    private XRect ToTopLeftOrigin(PageRect rect)
    {
        return new XRect(rect.Left, currentPageHeight - rect.Top, rect.Width, rect.Height);
    }
}
