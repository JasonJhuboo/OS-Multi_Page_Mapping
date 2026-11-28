using System.Security.Cryptography;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;

namespace OsMapping.Pdf;

public sealed class PdfPigImageStreamInspector : IPdfImageStreamInspector
{
    public IReadOnlySet<string> GetImageStreamHashes(byte[] pdfBytes)
    {
        HashSet<string> hashes = new HashSet<string>();
        using PdfDocument document = PdfDocument.Open(pdfBytes);
        foreach (Page page in document.GetPages())
        {
            foreach (IPdfImage image in page.GetImages())
            {
                byte[] hash = SHA256.HashData(image.RawMemory.Span);
                hashes.Add(Convert.ToHexString(hash));
            }
        }

        return hashes;
    }
}
