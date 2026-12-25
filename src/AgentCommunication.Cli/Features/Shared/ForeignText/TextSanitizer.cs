using System.Globalization;
using System.Text;

namespace AgentCommunication.Cli.Features.Shared.ForeignText;

internal sealed class TextSanitizer : ITextSanitizer
{
    private const string LineBreak = "\n";
    private const char Tab = '\t';
    private const char Space = ' ';

    private static readonly Rune LineBreakRune = new('\n');

    public string RemoveControlCharacters(string text)
    {
        string unified = text.ReplaceLineEndings(LineBreak).Replace(Tab, Space);
        IEnumerable<Rune> visible = unified.EnumerateRunes().Where(IsAllowed);

        return string.Concat(visible);
    }

    private static bool IsAllowed(Rune rune)
    {
        // Format — невидимі символи: зміна напрямку письма й «теги» U+E00xx, якими ховають текст від людини.
        return rune == LineBreakRune
            || Rune.GetUnicodeCategory(rune) is not (
                UnicodeCategory.Control
                or UnicodeCategory.Format
                or UnicodeCategory.LineSeparator
                or UnicodeCategory.ParagraphSeparator
                or UnicodeCategory.PrivateUse
                or UnicodeCategory.OtherNotAssigned);
    }
}
