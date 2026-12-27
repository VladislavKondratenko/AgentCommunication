using System.Globalization;
using System.Text;

namespace AgentCommunication.Telegram.Gateway;

/// <summary>
/// Назва файла лише для показу (X59): без розривів рядка й невидимих символів, якими справжнє розширення ховають від людини.
/// </summary>
internal static class FileNameBuilder
{
    private const string Ellipsis = "…";
    private const int MaximumLength = 100;
    // Кінець довший за будь-яке звичне розширення: саме за ним видно, що це за файл.
    private const int EndLength = 30;
    private const int StartLength = MaximumLength - EndLength - 1;

    /// <summary>Null — показувати нічого.</summary>
    public static string? BuildName(string? source)
    {
        IEnumerable<Rune> visible = (source ?? string.Empty).EnumerateRunes().Where(IsVisible);
        string name = string.Concat(visible).Trim();
        if (name.Length <= MaximumLength)
        {
            return name.Length == 0 ? null : name;
        }

        // Символ поза основною площиною займає два місця: половина його не є текстом.
        int endIndex = name.Length - EndLength;
        int startLength = char.IsHighSurrogate(name[StartLength - 1]) ? StartLength - 1 : StartLength;
        int endStart = char.IsLowSurrogate(name[endIndex]) ? endIndex + 1 : endIndex;
        return $"{name[..startLength]}{Ellipsis}{name[endStart..]}";
    }

    private static bool IsVisible(Rune rune)
    {
        return Rune.GetUnicodeCategory(rune) is not (
            UnicodeCategory.Control
            or UnicodeCategory.Format
            or UnicodeCategory.LineSeparator
            or UnicodeCategory.ParagraphSeparator);
    }
}
