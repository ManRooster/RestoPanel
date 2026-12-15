namespace RestoPanel;

internal static class AppDiagnostics
{
    public static string DirectoryPath { get; set; } = Path.Combine(Path.GetTempPath(), "RestoPanel-logs");
    public static void Record(Exception exception)
    {
        try
        {
            Directory.CreateDirectory(DirectoryPath);
            File.AppendAllText(Path.Combine(DirectoryPath, $"errors-{DateTime.Today:yyyyMMdd}.log"), $"[{DateTime.Now:O}] {exception}\n\n");
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }
}
