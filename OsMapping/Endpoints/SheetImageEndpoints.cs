using OsMapping.Models;
using OsMapping.Services;

namespace OsMapping.Endpoints;

public static class SheetImageEndpoints
{
    private const string JpegContentType = "image/jpeg";

    public static IEndpointRouteBuilder MapSheetImageEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/sheets/{id:guid}/image", GetSheetImage);
        return endpoints;
    }

    private static IResult GetSheetImage(Guid id, IMosaicService mosaic)
    {
        MapSheet? sheet = mosaic.Find(id);
        if (sheet is null)
        {
            return Results.NotFound();
        }

        return Results.File(sheet.Content.MapImageJpeg, JpegContentType);
    }
}
