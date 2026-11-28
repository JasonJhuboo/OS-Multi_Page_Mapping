namespace OsMapping.IntegrationTests.Support;

public static class SampleSheets
{
    private const string SampleFolderName = "MAP";

    public static byte[] Read(string fileName)
    {
        return File.ReadAllBytes(Path.Combine(FindSampleFolder(), fileName));
    }

    private static string FindSampleFolder()
    {
        DirectoryInfo? directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            string candidate = Path.Combine(directory.FullName, SampleFolderName);
            if (Directory.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException(
            $"Integration tests need the OS sample sheets in a '{SampleFolderName}' folder at the repository root (not committed - supply your own).");
    }
}
