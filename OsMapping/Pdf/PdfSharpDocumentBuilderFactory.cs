using PdfSharp.Fonts;

namespace OsMapping.Pdf;

public sealed class PdfSharpDocumentBuilderFactory : IPdfDocumentBuilderFactory
{
    static PdfSharpDocumentBuilderFactory()
    {
        if (OperatingSystem.IsWindows())
        {
            GlobalFontSettings.UseWindowsFontsUnderWindows = true;
        }
    }

    public IPdfDocumentBuilder Create()
    {
        return new PdfSharpDocumentBuilder();
    }
}
