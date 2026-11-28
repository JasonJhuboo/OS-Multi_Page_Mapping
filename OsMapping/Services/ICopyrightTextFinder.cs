using OsMapping.Models;

namespace OsMapping.Services;

public interface ICopyrightTextFinder
{
    string Find(IReadOnlyList<TextRun> runs);
}
