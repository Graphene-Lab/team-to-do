namespace TeamToDo.Core.Services;

/// <summary>Optional diagnostic log, enabled by the TEAMTODO_LOG environment variable.</summary>
public static class Diag
{
    private static readonly string Path =
        Environment.GetEnvironmentVariable("TEAMTODO_LOG") is { Length: > 0 } value ? value : null;

    public static bool Enabled => Path != null;

    public static void Log(string message)
    {
        if (Path == null)
            return;
        try
        {
            File.AppendAllText(Path, $"{DateTime.Now:HH:mm:ss.fff} {message}{Environment.NewLine}");
        }
        catch (Exception)
        {
            // the diagnostic log must never break the application
        }
    }
}
