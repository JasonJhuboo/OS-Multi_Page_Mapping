using OsMapping.Models;

namespace OsMapping.Services;

public sealed class CopyrightTextFinder : ICopyrightTextFinder
{
    private const string CopyrightSymbol = "©";
    private const double SameLineTolerancePoints = 1;

    public string Find(IReadOnlyList<TextRun> runs)
    {
        TextRun? symbol = FindCopyrightSymbol(runs);
        if (symbol is null)
        {
            return string.Empty;
        }

        List<TextRun> line = FindRunsOnSameLineFrom(symbol, runs);
        line.Sort((first, second) => first.Bounds.Left.CompareTo(second.Bounds.Left));

        List<string> words = new List<string>();
        foreach (TextRun run in line)
        {
            words.Add(run.Text);
        }

        return string.Join(' ', words);
    }

    private static TextRun? FindCopyrightSymbol(IReadOnlyList<TextRun> runs)
    {
        foreach (TextRun run in runs)
        {
            if (run.Text.StartsWith(CopyrightSymbol, StringComparison.Ordinal))
            {
                return run;
            }
        }

        return null;
    }

    private static List<TextRun> FindRunsOnSameLineFrom(TextRun symbol, IReadOnlyList<TextRun> runs)
    {
        List<TextRun> line = new List<TextRun>();
        foreach (TextRun run in runs)
        {
            bool onSameLine = Math.Abs(run.Bounds.Bottom - symbol.Bounds.Bottom) <= SameLineTolerancePoints;
            bool atOrAfterSymbol = run.Bounds.Left >= symbol.Bounds.Left;
            if (onSameLine && atOrAfterSymbol)
            {
                line.Add(run);
            }
        }

        return line;
    }
}
