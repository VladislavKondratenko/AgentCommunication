namespace CSharpStyleCheck.Tests.Support;

/// <summary>Тимчасовий каталог із файлами для тестів інструмента; видаляється разом із об'єктом.</summary>
internal sealed class TempWorkspace : IDisposable
{
    private readonly DirectoryInfo _directory;

    public TempWorkspace()
    {
        _directory = Directory.CreateTempSubdirectory();
    }

    public string Root => _directory.FullName;

    public string WriteFile(string relativePath, string content)
    {
        string fullPath = Path.Combine(Root, relativePath);
        string directory = Path.GetDirectoryName(fullPath) ?? Root;
        Directory.CreateDirectory(directory);
        File.WriteAllText(fullPath, content);
        return fullPath;
    }

    public void Dispose()
    {
        _directory.Delete(recursive: true);
    }
}
