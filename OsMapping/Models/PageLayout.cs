namespace OsMapping.Models;

public sealed record PageLayout(
    IReadOnlyList<PageWindow> Pages,
    int Rows,
    int Columns,
    PrintOptions Options,
    PrintScale Scale)
{
    public IReadOnlyList<PageWindow> EnabledPages => Pages.Where(page => page.Enabled).ToList();
}
