using System.Globalization;
using OsMapping.Models;

namespace OsMapping.Services;

public static class ScaleText
{
    public static string Format(OsScale scale)
    {
        return "1:" + ((int)scale).ToString("N0", CultureInfo.InvariantCulture);
    }
}
