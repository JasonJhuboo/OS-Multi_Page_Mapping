namespace OsMapping.Endpoints;

public static class EndpointRouteBuilderExtensions
{
    public static IEndpointRouteBuilder MapOsMappingEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapSheetImageEndpoints();
        endpoints.MapExportEndpoints();
        return endpoints;
    }
}
