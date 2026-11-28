namespace OsMapping.Pdf;

internal static class JpegSignature
{
    public static bool Matches(byte[] bytes)
    {
        return bytes.Length > 2 && bytes[0] == 0xFF && bytes[1] == 0xD8;
    }
}
