namespace OsMapping.Models;

public sealed record PageWindow(int Row, int Column, GridRect Area, bool Enabled);
