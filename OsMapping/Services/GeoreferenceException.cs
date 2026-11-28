namespace OsMapping.Services;

public sealed class GeoreferenceException : Exception
{
    public GeoreferenceException(string message)
        : base(message)
    {
    }
}
