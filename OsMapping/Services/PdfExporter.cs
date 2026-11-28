using OsMapping.Models;
using OsMapping.Pdf;

namespace OsMapping.Services;

public sealed class PdfExporter : IPdfExporter
{
    private const string CopyrightSeparator = "  ·  ";

    private readonly IPdfDocumentBuilderFactory builderFactory;
    private readonly IPdfImageStreamInspector imageStreamInspector;

    public PdfExporter(IPdfDocumentBuilderFactory builderFactory, IPdfImageStreamInspector imageStreamInspector)
    {
        this.builderFactory = builderFactory;
        this.imageStreamInspector = imageStreamInspector;
    }

    public byte[] Export(IReadOnlyList<SheetRegion> regions, PageLayout layout)
    {
        IReadOnlyList<PageWindow> pages = layout.EnabledPages;
        if (pages.Count == 0)
        {
            throw new ArgumentException("There are no pages selected to export.", nameof(layout));
        }

        List<MapSheet> usedSheets = new List<MapSheet>();
        byte[] pdfBytes;
        using (IPdfDocumentBuilder builder = builderFactory.Create())
        {
            Dictionary<Guid, int> sourcePageHandles = new Dictionary<Guid, int>();
            for (int pageIndex = 0; pageIndex < pages.Count; pageIndex++)
            {
                PageWindow page = pages[pageIndex];
                OutputPageGeometry geometry = new OutputPageGeometry(page.Area, layout.Options, layout.Scale);
                builder.AddPage(geometry.PaperWidthPoints, geometry.PaperHeightPoints);
                DrawRegionsOnPage(builder, regions, page, geometry, sourcePageHandles, usedSheets);

                bool isLastPage = pageIndex == pages.Count - 1;
                if (isLastPage)
                {
                    DrawCopyright(builder, usedSheets, geometry);
                }
            }

            pdfBytes = builder.Save();
        }

        RequireLosslessImages(pdfBytes, usedSheets);
        return pdfBytes;
    }

    private static void DrawRegionsOnPage(
        IPdfDocumentBuilder builder,
        IReadOnlyList<SheetRegion> regions,
        PageWindow page,
        OutputPageGeometry geometry,
        Dictionary<Guid, int> sourcePageHandles,
        List<MapSheet> usedSheets)
    {
        foreach (SheetRegion region in regions)
        {
            GridRect visibleArea = page.Area.Intersect(region.OwnedArea);
            if (visibleArea.IsEmpty)
            {
                continue;
            }

            MapSheet sheet = region.Sheet;
            if (!sourcePageHandles.TryGetValue(sheet.Id, out int handle))
            {
                handle = builder.ImportSourcePage(sheet.PdfBytes);
                sourcePageHandles[sheet.Id] = handle;
                usedSheets.Add(sheet);
            }

            builder.DrawSourcePage(handle, geometry.ToOutputPage(visibleArea), geometry.PlacementFor(sheet.Transform));
        }
    }

    private static void DrawCopyright(IPdfDocumentBuilder builder, List<MapSheet> usedSheets, OutputPageGeometry geometry)
    {
        List<string> distinctLines = new List<string>();
        foreach (MapSheet sheet in usedSheets)
        {
            bool isNewLine = sheet.CopyrightText.Length > 0 && !distinctLines.Contains(sheet.CopyrightText);
            if (isNewLine)
            {
                distinctLines.Add(sheet.CopyrightText);
            }
        }

        if (distinctLines.Count == 0)
        {
            return;
        }

        builder.DrawTextStrip(string.Join(CopyrightSeparator, distinctLines), geometry.MapArea);
    }

    private void RequireLosslessImages(byte[] pdfBytes, List<MapSheet> usedSheets)
    {
        HashSet<string> sourceHashes = new HashSet<string>();
        foreach (MapSheet sheet in usedSheets)
        {
            sourceHashes.UnionWith(imageStreamInspector.GetImageStreamHashes(sheet.PdfBytes));
        }

        IReadOnlySet<string> outputHashes = imageStreamInspector.GetImageStreamHashes(pdfBytes);
        if (!outputHashes.SetEquals(sourceHashes))
        {
            throw new LosslessCheckFailedException(
                "The exported PDF's images are not byte-identical to the original map images, so the export was stopped.");
        }
    }
}
