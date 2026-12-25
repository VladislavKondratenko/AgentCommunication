namespace AgentCommunication.Domain.Messages;

/// <summary>Зводить значення до одного рядка: перенос усередині значення міг би підробити сусіднє поле.</summary>
internal static class SingleLineText
{
    private const char Space = ' ';

    public static string NormalizeSpaces(string text)
    {
        // Split без розділювачів ділить за будь-яким пробільним символом, зокрема U+0085, U+2028 і U+2029.
        string[] words = text.Split(default(char[]), StringSplitOptions.RemoveEmptyEntries);

        return string.Join(Space, words);
    }

    public static IReadOnlyList<string> NormalizeItems(IEnumerable<string> items)
    {
        return [.. items.Select(NormalizeSpaces).Where(x => x.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase)];
    }
}
