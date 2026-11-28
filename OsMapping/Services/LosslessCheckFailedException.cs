namespace OsMapping.Services;

public sealed class LosslessCheckFailedException : Exception
{
    public LosslessCheckFailedException(string message)
        : base(message)
    {
    }
}
