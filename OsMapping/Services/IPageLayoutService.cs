using OsMapping.Models;

namespace OsMapping.Services;

public interface IPageLayoutService
{
    PageLayout Layout(GridRect selection, PrintOptions options, PrintScale scale);
}
