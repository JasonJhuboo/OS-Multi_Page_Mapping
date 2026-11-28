namespace OsMapping.Services;

public sealed class UnsupportedScaleException : Exception
{
    public UnsupportedScaleException(string message)
        : base(message)
    {
    }
}
