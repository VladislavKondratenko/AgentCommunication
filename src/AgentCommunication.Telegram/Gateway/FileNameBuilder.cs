using System.Globalization;
using System.Text;

namespace AgentCommunication.Telegram.Gateway;

/// <summary>
/// Назва файла лише для показу (X59): без розривів рядка й невидимих символів, якими справжнє розширення ховають від людини.
/// </summary>
internal static class FileNameBuilder
{
    private const int MaximumLength = 100;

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
        bool isSplit = char.IsHighSurrogate(name[MaximumLength - 1]);
        int length = isSplit ? MaximumLength - 1 : MaximumLength;
        return name[..length].TrimEnd();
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
