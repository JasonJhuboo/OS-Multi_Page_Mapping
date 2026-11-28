using OsMapping.Services;

namespace OsMapping.Endpoints;

public static class ExportEndpoints
{
    private const string PdfContentType = "application/pdf";
    private const string DownloadFileName = "os-map-print.pdf";

    public static IEndpointRouteBuilder MapExportEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/export/{id:guid}", GetExport);
        return endpoints;
    }

    private static IResult GetExport(Guid id, bool? download, IExportStore exportStore)
    {
        byte[]? pdfBytes = exportStore.Find(id);
        if (pdfBytes is null)
        {
            return Results.NotFound();
        }

        if (download == true)
        {
            return Results.File(pdfBytes, PdfContentType, DownloadFileName);
        }

        return Results.File(pdfBytes, PdfContentType);
    }
}
