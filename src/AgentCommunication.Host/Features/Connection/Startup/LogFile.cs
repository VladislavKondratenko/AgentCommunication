namespace AgentCommunication.Host.Features.Connection.Startup;

/// <summary>Файл журналу обмеженого розміру: поточний і один попередній.</summary>
internal sealed class LogFile
{
    private const string FileName = "host.log";
    private const string PreviousFileName = "host.previous.log";
    private const long MaximumBytes = 1024 * 1024;

    private readonly string _path;
    private readonly string _previousPath;
    private readonly Lock _writeLock = new();

    public LogFile(string dataFolder)
    {
        _path = Path.Combine(dataFolder, FileName);
        _previousPath = Path.Combine(dataFolder, PreviousFileName);
    }

    public void AppendEntry(string entry)
    {
        lock (_writeLock)
        {
            try
            {
                ReplaceFullFile();
                File.AppendAllText(_path, entry);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                // Повний диск чи відкритий у редакторі журнал не повинен зупиняти роботу агентів.
            }
        }
    }

    private void ReplaceFullFile()
    {
        FileInfo file = new(_path);
        if (file.Exists && file.Length >= MaximumBytes)
        {
            file.MoveTo(_previousPath, overwrite: true);
        }
    }
}
