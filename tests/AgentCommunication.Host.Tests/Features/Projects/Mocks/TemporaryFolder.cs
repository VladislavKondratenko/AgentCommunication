namespace AgentCommunication.Host.Tests.Features.Projects.Mocks;

/// <summary>Унікальна тека тесту, яку він сам прибирає (T5).</summary>
internal sealed class TemporaryFolder : IDisposable
{
    private const string Prefix = "agentcomm-host-";

    public TemporaryFolder()
    {
        Path = Directory.CreateTempSubdirectory(Prefix).FullName;
    }

    public string Path { get; }

    public string WriteFile(string relativePath, string content)
    {
        string path = System.IO.Path.Combine(Path, relativePath);
        string folder = System.IO.Path.GetDirectoryName(path) ?? Path;
        Directory.CreateDirectory(folder);
        File.WriteAllText(path, content);
        return path;
    }

    public string CreateFolder(string relativePath)
    {
        string path = System.IO.Path.Combine(Path, relativePath);
        return Directory.CreateDirectory(path).FullName;
    }

    public void Dispose()
    {
        Directory.Delete(Path, recursive: true);
    }
}
