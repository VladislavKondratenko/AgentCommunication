using System.Globalization;
using System.Text;
using AgentCommunication.Domain.Messages;

namespace AgentCommunication.Domain.Claims;

internal sealed class ClaimMessageParser : IClaimMessageParser
{
    private const int HeaderLineCount = 1;

    private static readonly char[] LineSeparators = ['\r', '\n'];
    private static readonly char[] ClosingPunctuation = ['.', '!'];

    public ClaimDetails? ParseClaim(string text)
    {
        IReadOnlyList<string> lines = ReadAgentLines(text);
        if (lines.Count == 0)
        {
            return null;
        }

        string? summary = FindFieldValue(lines[0], ClaimFormat.SummaryLabel);
        IReadOnlyList<string> fields = [.. lines.Skip(HeaderLineCount)];
        IReadOnlyList<string> zone = RepositoryPath.NormalizeAll(ReadItems(fields, ClaimFormat.ZoneLabel));

        // Без гілки заявка лишається чинною: інакше випадкове редагування мовчки сховало б її від інших (X8).
        string branch = ReadValues(fields, ClaimFormat.BranchLabel).FirstOrDefault() ?? string.Empty;
        if (summary is null || zone.Count == 0)
        {
            return null;
        }

        return new()
        {
            Summary = summary,
            Context = ReadValues(fields, ClaimFormat.ContextLabel).FirstOrDefault() ?? string.Empty,
            Zone = zone,
            Branch = branch,
            Contracts = ReadItems(fields, ClaimFormat.ContractsLabel),
            Decisions = ReadItems(fields, ClaimFormat.DecisionsLabel),
            RoadmapItems = ReadItems(fields, ClaimFormat.RoadmapLabel),
        };
    }

    public ClaimClosingKind ParseClosing(string text)
    {
        // «Готово» з продовженням — звичайна відповідь: закрита нею заявка мовчки зникла б з-під чужої уваги.
        if (ReadAgentLines(text) is not [string line])
        {
            return ClaimClosingKind.None;
        }

        string header = TrimDecoration(line).TrimEnd(ClosingPunctuation);
        if (string.Equals(header, ClaimFormat.DoneText, StringComparison.OrdinalIgnoreCase))
        {
            return ClaimClosingKind.Done;
        }

        return string.Equals(header, ClaimFormat.WithdrawnText, StringComparison.OrdinalIgnoreCase)
            ? ClaimClosingKind.Withdrawn
            : ClaimClosingKind.None;
    }

    private static IReadOnlyList<string> ReadAgentLines(string text)
    {
        if (AgentMark.IsMarked(text) is false)
        {
            return [];
        }

        string body = text.TrimStart()[AgentMark.Value.Length..];

        return [.. body.Split(LineSeparators).Select(SingleLineText.NormalizeSpaces).Where(x => x.Length > 0)];
    }

    private static IReadOnlyList<string> ReadItems(IReadOnlyList<string> lines, string label)
    {
        IEnumerable<string> items = ReadValues(lines, label).SelectMany(x => x.Split(ClaimFormat.ItemSeparator));

        return SingleLineText.NormalizeItems(items);
    }

    private static IEnumerable<string> ReadValues(IReadOnlyList<string> lines, string label)
    {
        return lines.Select(line => FindFieldValue(line, label)).OfType<string>();
    }

    // Емоджі навколо назви поля чи закриття — лише вигляд: наступні версії зможуть їх додати, не сховавши заявку.
    private static string TrimDecoration(string text)
    {
        IEnumerable<Rune> runes = text.EnumerateRunes().SkipWhile(IsDecoration).Reverse().SkipWhile(IsDecoration).Reverse();

        return string.Concat(runes);
    }

    private static bool IsDecoration(Rune rune)
    {
        // Крім самого символу емоджі має відтінок, селектор вигляду (U+FE0F) і з'єднувач (U+200D).
        return Rune.IsWhiteSpace(rune)
            || Rune.GetUnicodeCategory(rune) is UnicodeCategory.OtherSymbol
                or UnicodeCategory.ModifierSymbol
                or UnicodeCategory.NonSpacingMark
                or UnicodeCategory.Format;
    }

    private static string? FindFieldValue(string line, string label)
    {
        int separatorIndex = line.IndexOf(ClaimFormat.LabelSeparator);
        if (separatorIndex < 0)
        {
            return null;
        }

        string lineLabel = TrimDecoration(line[..separatorIndex]);
        string value = line[(separatorIndex + 1)..].TrimStart();
        bool isMatch = lineLabel.Equals(label, StringComparison.OrdinalIgnoreCase);

        return isMatch && value.Length > 0 ? value : null;
    }
}
