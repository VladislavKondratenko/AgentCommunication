namespace CSharpStyleCheck.Checks.Arguments;

/// <summary>
/// Файли, де S22 не перевіряється всередині тіл лямбд: запити EF не можна розривати на змінні (дерево виразів),
/// а лямбди-білдери бібліотек у налаштуваннях вкладені за задумом API. Набір правити лише тут.
/// </summary>
internal static class LambdaBodyExemptFiles
{
    private static readonly char[] PathSeparators = ['/', '\\'];

    private static readonly string[] FileNameSuffixes = ["Repository.cs", "Configuration.cs", "Extensions.cs"];

    private static readonly string[] FileNames = ["Registrations.cs", "Program.cs"];

    private static readonly string[] DirectoryNames = ["Repositories"];

    public static bool IsExempt(string path)
    {
        string[] segments = path.Split(PathSeparators);
        string fileName = segments[^1];
        bool hasExemptName = FileNames.Contains(fileName);
        bool hasExemptSuffix = FileNameSuffixes.Any(suffix => fileName.EndsWith(suffix, StringComparison.Ordinal));
        bool isInExemptDirectory = segments[..^1].Intersect(DirectoryNames).Any();
        return hasExemptName || hasExemptSuffix || isInExemptDirectory;
    }
}
