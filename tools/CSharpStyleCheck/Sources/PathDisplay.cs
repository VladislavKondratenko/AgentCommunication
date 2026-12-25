namespace CSharpStyleCheck.Sources;

/// <summary>Шлях для виводу: відносно поточного каталогу, з `/`; поза ним — абсолютний.</summary>
internal static class PathDisplay
{
    private const string ParentPrefix = "..";

    public static string Format(string path, string baseDirectory)
    {
        string absolute = Path.GetFullPath(path);
        string relative = Path.GetRelativePath(baseDirectory, absolute);
        bool isOutside = relative.StartsWith(ParentPrefix, StringComparison.Ordinal) || Path.IsPathRooted(relative);
        string chosen = isOutside ? absolute : relative;
        return chosen.Replace('\\', '/');
    }
}
