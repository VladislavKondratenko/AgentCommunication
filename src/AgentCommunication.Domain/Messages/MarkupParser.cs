using System.Text.RegularExpressions;

namespace AgentCommunication.Domain.Messages;

internal sealed partial class MarkupParser : IMarkupParser
{
    private const string LineBreak = "\n";
    private const string Bullet = "•";
    private const string InnerText = "$1";
    private const int MarkersLength = 4;

    public StyledText Parse(string text)
    {
        // Межа теж зводить кінці рядків; зроблене пізніше, це зсунуло б частини.
        string source = MatchListDash().Replace(text.ReplaceLineEndings(LineBreak), Bullet);
        IEnumerable<MessageSpan> spans = MatchBold().Matches(source).Select(BuildSpan);

        return new() { Text = MatchBold().Replace(source, InnerText), Spans = [.. spans] };
    }

    // Зірочки впритул до літери, риски чи третьої зірочки — це маска шляху (src/**), а не виділення.
    [GeneratedRegex(@"(?<![\w/*])\*\*(?=[^\s*])([^*\n]+?)(?<=\S)\*\*(?![\w/*])")]
    private static partial Regex MatchBold();

    [GeneratedRegex(@"^-(?= \S)", RegexOptions.Multiline)]
    private static partial Regex MatchListDash();

    private static MessageSpan BuildSpan(Match match, int index)
    {
        // Зірочки попередніх виділень із тексту вже прибрано.
        return new()
        {
            Offset = match.Index - (index * MarkersLength),
            Length = match.Length - MarkersLength,
            Style = MessageStyle.Bold,
        };
    }
}
