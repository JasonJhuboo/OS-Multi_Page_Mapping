namespace OsMapping.Models;

public sealed record ImportOutcome(string FileName, MapSheet? Sheet, string? Error)
{
    public bool Succeeded => Sheet is not null;

    public static ImportOutcome Success(MapSheet sheet)
    {
        return new ImportOutcome(sheet.FileName, sheet, null);
    }

    public static ImportOutcome Failure(string fileName, string error)
    {
        return new ImportOutcome(fileName, null, error);
    }
}
