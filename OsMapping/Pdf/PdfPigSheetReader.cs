using OsMapping.Models;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Core;

namespace OsMapping.Pdf;

public sealed class PdfPigSheetReader : IPdfSheetReader
{
    public PdfSheetContent Read(byte[] pdfBytes)
    {
        using PdfDocument document = PdfDocument.Open(pdfBytes);
        if (document.NumberOfPages != 1)
        {
            throw new InvalidDataException($"Expected a single-page map sheet but found {document.NumberOfPages} pages.");
        }

        Page page = document.GetPage(1);
        IPdfImage mapImage = FindLargestImage(page);
        byte[] mapImageBytes = mapImage.RawMemory.ToArray();
        if (!JpegSignature.Matches(mapImageBytes))
        {
            throw new InvalidDataException("The map image in this PDF is not a JPEG.");
        }

        return new PdfSheetContent(
            page.Width,
            page.Height,
            ToPageRect(mapImage.BoundingBox),
            ReadTextRuns(page),
            mapImageBytes);
    }

    private static IPdfImage FindLargestImage(Page page)
    {
        IPdfImage? largest = null;
        double largestArea = 0;
        foreach (IPdfImage image in page.GetImages())
        {
            double area = image.BoundingBox.Width * image.BoundingBox.Height;
            if (area > largestArea)
            {
                largest = image;
                largestArea = area;
            }
        }

        return largest ?? throw new InvalidDataException("No map image was found in this PDF.");
    }

    private static List<TextRun> ReadTextRuns(Page page)
    {
        List<TextRun> runs = new List<TextRun>();
        foreach (Word word in page.GetWords())
        {
            runs.Add(new TextRun(word.Text, ToPageRect(word.BoundingBox)));
        }

        return runs;
    }

    private static PageRect ToPageRect(PdfRectangle rectangle)
    {
        return new PageRect(
            Math.Min(rectangle.Left, rectangle.Right),
            Math.Min(rectangle.Bottom, rectangle.Top),
            Math.Max(rectangle.Left, rectangle.Right),
            Math.Max(rectangle.Bottom, rectangle.Top));
    }
}
