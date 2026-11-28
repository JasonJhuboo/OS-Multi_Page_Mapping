using System.Globalization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.JSInterop;
using OsMapping.Models;
using OsMapping.Services;

namespace OsMapping.Components.Pages;

public partial class Home : IAsyncDisposable
{
    private const long MaximumUploadBytes = 50 * 1024 * 1024;
    private const int MaximumFilesPerUpload = 100;
    private const string MapCanvasModulePath = "./js/mapCanvas.js";
    private const string MarginPreferenceKey = "osMapping.marginMillimetres";
    private const double MetresPerKilometre = 1000;

    private readonly List<ImportOutcome> importResults = new List<ImportOutcome>();

    private ElementReference canvasElement;
    private IJSObjectReference? mapCanvas;
    private DotNetObjectReference<Home>? selfReference;

    private GridRect? selection;
    private PageLayout? currentLayout;
    private int portraitPageCount;
    private int landscapePageCount;

    private PageOrientation orientation = PageOrientation.Portrait;
    private double overlapMillimetres = PrintOptions.DefaultOverlapMillimetres;
    private double marginMillimetres = PrintOptions.DefaultMarginMillimetres;

    private bool selectMode;
    private bool snapToKilometre;
    private bool isImporting;
    private bool isExporting;
    private string? errorMessage;
    private string? lastPrintUrl;

    [Inject]
    private IMosaicService Mosaic { get; set; } = default!;

    [Inject]
    private ISheetImporter Importer { get; set; } = default!;

    [Inject]
    private IPageLayoutService LayoutService { get; set; } = default!;

    [Inject]
    private ICoverageFitter CoverageFitter { get; set; } = default!;

    [Inject]
    private IPdfExporter Exporter { get; set; } = default!;

    [Inject]
    private ICalibrationPageExporter CalibrationExporter { get; set; } = default!;

    [Inject]
    private IExportStore ExportStore { get; set; } = default!;

    [Inject]
    private IJSRuntime JS { get; set; } = default!;

    private bool HasSheets => Mosaic.Sheets.Count > 0;

    private int TotalPageCount => currentLayout?.Pages.Count ?? 0;

    private int EnabledPageCount => currentLayout?.EnabledPages.Count ?? 0;

    private int PagesWithBlankAreas => currentLayout is null ? 0 : CoverageFitter.CountPagesWithBlankAreas(currentLayout, Mosaic.GetSheetRegions());

    private bool CanExport => selection is not null && EnabledPageCount > 0 && !isExporting;

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender)
        {
            return;
        }

        selfReference = DotNetObjectReference.Create(this);
        mapCanvas = await JS.InvokeAsync<IJSObjectReference>("import", MapCanvasModulePath);
        await mapCanvas.InvokeVoidAsync("init", canvasElement, selfReference);
        await LoadMarginPreference();
        await RefreshCanvasSheets();
        StateHasChanged();
    }

    [JSInvokable]
    public async Task OnSelectionChanged(double west, double south, double east, double north)
    {
        GridRect drawnRect = GridRect.FromCorners(west, south, east, north);
        if (drawnRect.IsEmpty)
        {
            return;
        }

        selection = snapToKilometre ? drawnRect.ExpandToMultipleOf(MetresPerKilometre) : drawnRect;
        await mapCanvas!.InvokeVoidAsync("setSelection", ToCanvasBounds(selection));
        await RecomputeLayout();
        StateHasChanged();
    }

    [JSInvokable]
    public async Task OnPageToggled(int row, int column)
    {
        if (currentLayout is null)
        {
            return;
        }

        currentLayout = currentLayout with { Pages = TogglePage(currentLayout.Pages, row, column) };
        await SendLayoutToCanvas();
        StateHasChanged();
    }

    public async ValueTask DisposeAsync()
    {
        if (mapCanvas is not null)
        {
            try
            {
                await mapCanvas.InvokeVoidAsync("dispose");
                await mapCanvas.DisposeAsync();
            }
            catch (JSDisconnectedException)
            {
            }
        }

        selfReference?.Dispose();
    }

    private async Task OnFilesSelected(InputFileChangeEventArgs args)
    {
        isImporting = true;
        errorMessage = null;
        importResults.Clear();
        IReadOnlyList<IBrowserFile> files = args.GetMultipleFiles(MaximumFilesPerUpload);
        foreach (IBrowserFile file in files)
        {
            ImportOutcome outcome = await ImportFile(file);
            importResults.Add(outcome);
        }

        isImporting = false;
        await OnSheetsChanged();
    }

    private async Task<ImportOutcome> ImportFile(IBrowserFile file)
    {
        try
        {
            byte[] pdfBytes = await ReadAllBytes(file);
            ImportOutcome imported = await Task.Run(() => Importer.Import(file.Name, pdfBytes));
            if (imported.Sheet is null)
            {
                return imported;
            }

            return Mosaic.Add(imported.Sheet);
        }
        catch (Exception exception)
        {
            return ImportOutcome.Failure(file.Name, exception.Message);
        }
    }

    private static async Task<byte[]> ReadAllBytes(IBrowserFile file)
    {
        await using Stream uploadStream = file.OpenReadStream(maxAllowedSize: MaximumUploadBytes);
        using MemoryStream buffer = new MemoryStream();
        await uploadStream.CopyToAsync(buffer);
        return buffer.ToArray();
    }

    private async Task RemoveSheet(Guid sheetId)
    {
        Mosaic.Remove(sheetId);
        await OnSheetsChanged();
    }

    private async Task ClearAllSheets()
    {
        Mosaic.Clear();
        importResults.Clear();
        await OnSheetsChanged();
    }

    private async Task OnSheetsChanged()
    {
        if (!HasSheets)
        {
            await ClearSelection();
        }

        await RefreshCanvasSheets();
        await RecomputeLayout();
    }

    private async Task ClearSelection()
    {
        selection = null;
        if (mapCanvas is not null)
        {
            await mapCanvas.InvokeVoidAsync("clearSelection");
        }
    }

    private async Task RefreshCanvasSheets()
    {
        if (mapCanvas is null)
        {
            return;
        }

        await mapCanvas.InvokeVoidAsync("setSheets", BuildCanvasSheets());
        await FitToMosaic();
    }

    private async Task FitToMosaic()
    {
        GridRect? extent = Mosaic.Extent;
        if (mapCanvas is null || extent is null)
        {
            return;
        }

        await mapCanvas.InvokeVoidAsync("fitTo", ToCanvasBounds(extent));
    }

    private List<object> BuildCanvasSheets()
    {
        List<object> canvasSheets = new List<object>();
        foreach (SheetRegion region in Mosaic.GetSheetRegions())
        {
            canvasSheets.Add(ToCanvasSheet(region));
        }

        return canvasSheets;
    }

    private static object ToCanvasSheet(SheetRegion region)
    {
        Guid sheetId = region.Sheet.Id;
        return new
        {
            id = sheetId,
            imageUrl = $"/sheets/{sheetId}/image",
            extent = ToCanvasBounds(region.Sheet.Extent),
            owned = ToCanvasBounds(region.OwnedArea),
        };
    }

    private static object ToCanvasPage(PageWindow page)
    {
        return new
        {
            row = page.Row,
            column = page.Column,
            area = ToCanvasBounds(page.Area),
            enabled = page.Enabled,
        };
    }

    private static object ToCanvasBounds(GridRect rect)
    {
        return new
        {
            west = rect.West,
            south = rect.South,
            east = rect.East,
            north = rect.North,
        };
    }

    private async Task RecomputeLayout()
    {
        currentLayout = null;
        portraitPageCount = 0;
        landscapePageCount = 0;
        PrintScale? printScale = Mosaic.SessionPrintScale;
        if (selection is not null && printScale is not null)
        {
            CalculateLayouts(selection, printScale);
        }

        await SendLayoutToCanvas();
    }

    private void CalculateLayouts(GridRect area, PrintScale printScale)
    {
        try
        {
            PageLayout portrait = BuildLayout(area, PageOrientation.Portrait, printScale);
            PageLayout landscape = BuildLayout(area, PageOrientation.Landscape, printScale);
            portraitPageCount = portrait.Pages.Count;
            landscapePageCount = landscape.Pages.Count;
            currentLayout = orientation == PageOrientation.Portrait ? portrait : landscape;
        }
        catch (Exception exception)
        {
            errorMessage = exception.Message;
        }
    }

    private PageLayout BuildLayout(GridRect area, PageOrientation pageOrientation, PrintScale printScale)
    {
        PageLayout layout = LayoutService.Layout(area, BuildOptions(pageOrientation), printScale);
        GridRect? coverage = Mosaic.Extent;
        if (coverage is null)
        {
            return layout;
        }

        return CoverageFitter.KeepInsideCoverage(layout, area, coverage);
    }

    private PrintOptions BuildOptions(PageOrientation pageOrientation)
    {
        return new PrintOptions(pageOrientation, marginMillimetres, overlapMillimetres);
    }

    private async Task SendLayoutToCanvas()
    {
        if (mapCanvas is null)
        {
            return;
        }

        List<object> canvasPages = new List<object>();
        if (currentLayout is not null)
        {
            foreach (PageWindow page in currentLayout.Pages)
            {
                canvasPages.Add(ToCanvasPage(page));
            }
        }

        await mapCanvas.InvokeVoidAsync("setLayout", canvasPages);
    }

    private static List<PageWindow> TogglePage(IReadOnlyList<PageWindow> pages, int row, int column)
    {
        List<PageWindow> toggledPages = new List<PageWindow>(pages.Count);
        foreach (PageWindow page in pages)
        {
            bool isClickedPage = page.Row == row && page.Column == column;
            toggledPages.Add(isClickedPage ? page with { Enabled = !page.Enabled } : page);
        }

        return toggledPages;
    }

    private async Task SetOrientation(PageOrientation newOrientation)
    {
        orientation = newOrientation;
        await RecomputeLayout();
    }

    private async Task OnOverlapChanged()
    {
        overlapMillimetres = Math.Clamp(overlapMillimetres, PrintOptions.MinimumOverlapMillimetres, PrintOptions.MaximumOverlapMillimetres);
        await RecomputeLayout();
    }

    private async Task OnMarginChanged()
    {
        marginMillimetres = Math.Clamp(marginMillimetres, PrintOptions.MinimumMarginMillimetres, PrintOptions.MaximumMarginMillimetres);
        await SaveMarginPreference();
        await RecomputeLayout();
    }

    private async Task LoadMarginPreference()
    {
        string? storedMargin = await mapCanvas!.InvokeAsync<string?>("getPreference", MarginPreferenceKey);
        if (double.TryParse(storedMargin, NumberStyles.Float, CultureInfo.InvariantCulture, out double parsedMargin))
        {
            marginMillimetres = Math.Clamp(parsedMargin, PrintOptions.MinimumMarginMillimetres, PrintOptions.MaximumMarginMillimetres);
        }
    }

    private async Task SaveMarginPreference()
    {
        if (mapCanvas is null)
        {
            return;
        }

        string marginText = marginMillimetres.ToString(CultureInfo.InvariantCulture);
        await mapCanvas.InvokeVoidAsync("setPreference", MarginPreferenceKey, marginText);
    }

    private async Task ToggleSelectMode()
    {
        selectMode = !selectMode;
        if (mapCanvas is not null)
        {
            await mapCanvas.InvokeVoidAsync("setSelectMode", selectMode);
        }
    }

    private Task Print()
    {
        return ExportAndDeliver("openUrl", download: false);
    }

    private Task DownloadPdf()
    {
        return ExportAndDeliver("download", download: true);
    }

    private async Task ExportAndDeliver(string deliveryFunction, bool download)
    {
        if (currentLayout is null || mapCanvas is null)
        {
            return;
        }

        isExporting = true;
        errorMessage = null;
        try
        {
            Guid exportId = await CreateExport(currentLayout);
            string exportUrl = ExportUrl(exportId, download);
            if (!download)
            {
                lastPrintUrl = exportUrl;
            }

            await mapCanvas.InvokeVoidAsync(deliveryFunction, exportUrl);
        }
        catch (LosslessCheckFailedException exception)
        {
            errorMessage = $"The PDF could not be produced without loss of map quality: {exception.Message}";
        }
        catch (Exception exception)
        {
            errorMessage = exception.Message;
        }
        finally
        {
            isExporting = false;
        }
    }

    private async Task<Guid> CreateExport(PageLayout layout)
    {
        IReadOnlyList<SheetRegion> regions = Mosaic.GetSheetRegions();
        byte[] pdfBytes = await Task.Run(() => Exporter.Export(regions, layout));
        return ExportStore.Store(pdfBytes);
    }

    private async Task PrintCalibrationPage()
    {
        PrintScale? printScale = Mosaic.SessionPrintScale;
        OsScale? sessionScale = Mosaic.SessionScale;
        if (mapCanvas is null || printScale is null || sessionScale is null)
        {
            return;
        }

        errorMessage = null;
        try
        {
            byte[] pdfBytes = CalibrationExporter.Export(printScale, sessionScale.Value, marginMillimetres);
            Guid exportId = ExportStore.Store(pdfBytes);
            lastPrintUrl = ExportUrl(exportId, download: false);
            await mapCanvas.InvokeVoidAsync("openUrl", lastPrintUrl);
        }
        catch (Exception exception)
        {
            errorMessage = exception.Message;
        }
    }

    private static string ExportUrl(Guid exportId, bool download)
    {
        string downloadFlag = download ? "true" : "false";
        return $"/export/{exportId}?download={downloadFlag}";
    }

    private void DismissError()
    {
        errorMessage = null;
    }

    private static string DescribePageCount(int count)
    {
        return count == 1 ? "1 page" : $"{count} pages";
    }
}
