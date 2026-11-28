using OsMapping.Components;
using OsMapping.Endpoints;
using OsMapping.Pdf;
using OsMapping.Services;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddSingleton<IPdfSheetReader, PdfPigSheetReader>();
builder.Services.AddSingleton<IPdfImageStreamInspector, PdfPigImageStreamInspector>();
builder.Services.AddSingleton<IPdfDocumentBuilderFactory, PdfSharpDocumentBuilderFactory>();
builder.Services.AddSingleton<IGeoreferencer, Georeferencer>();
builder.Services.AddSingleton<IScaleClassifier, ScaleClassifier>();
builder.Services.AddSingleton<ICopyrightTextFinder, CopyrightTextFinder>();
builder.Services.AddSingleton<ISheetImporter, SheetImporter>();
builder.Services.AddSingleton<IMosaicService, MosaicService>();
builder.Services.AddSingleton<IPageLayoutService, PageLayoutService>();
builder.Services.AddSingleton<ICoverageFitter, CoverageFitter>();
builder.Services.AddSingleton<IPdfExporter, PdfExporter>();
builder.Services.AddSingleton<ICalibrationPageExporter, CalibrationPageExporter>();
builder.Services.AddSingleton<IExportStore, ExportStore>();

WebApplication app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseAntiforgery();

app.MapStaticAssets();
app.MapOsMappingEndpoints();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
