namespace CSharpStyleCheck.Checks.Names;

/// <summary>Розбір PascalCase-назви на слова.</summary>
internal static class NameWords
{
    private const char WordSeparator = '_';

    public static string ExtractFirstWord(string name)
    {
        string trimmed = name.TrimStart(WordSeparator);
        if (trimmed.Length == 0)
        {
            return string.Empty;
        }

        int end = 1;
        while (end < trimmed.Length && IsWordBoundary(trimmed[end]) is false)
        {
            end++;
        }

        return trimmed[..end];
    }

    private static bool IsWordBoundary(char symbol)
    {
        return char.IsUpper(symbol) || char.IsLetter(symbol) is false;
    }
}
