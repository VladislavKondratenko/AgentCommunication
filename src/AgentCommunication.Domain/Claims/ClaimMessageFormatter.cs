using AgentCommunication.Domain.Errors;
using AgentCommunication.Domain.Messages;
using AgentCommunication.Domain.Resources;

namespace AgentCommunication.Domain.Claims;

internal sealed class ClaimMessageFormatter : IClaimMessageFormatter
{
    private const char LineBreak = '\n';
    private const string ParagraphBreak = "\n\n";
    // Два-три речення: довший текст на телефоні не читають, а в групу міг би піти запит людини.
    private const int ContextMaximumLength = 400;

    public StyledText FormatClaim(ClaimDetails details)
    {
        string summary = ReadRequiredValue(details.Summary, Texts.SummaryEmpty);
        string headline = FormatField(ClaimFormat.SummaryLabel, summary);
        IReadOnlyList<string> context = FormatContext(details.Context);
        string introduction = string.Join(ParagraphBreak, [headline, .. context]);
        IReadOnlyList<string> lines = FormatSpecifics(details);
        string specifics = string.Join(LineBreak, lines);
        int specificsStart = introduction.Length + ParagraphBreak.Length;

        return new()
        {
            Text = $"{introduction}{ParagraphBreak}{specifics}",
            Spans =
            [
                new() { Offset = 0, Length = headline.Length, Style = MessageStyle.Bold },
                .. context.Select(x => BuildContextSpan(headline, x)),
                new() { Offset = specificsStart, Length = specifics.Length, Style = MessageStyle.Quote },
                .. BuildLabelSpans(lines, specificsStart),
            ],
        };
    }

    public StyledText FormatClosing(ClaimClosingKind kind)
    {
        string text = kind switch
        {
            ClaimClosingKind.Done => $"{ClaimFormat.DoneEmoji} {ClaimFormat.DoneText}",
            ClaimClosingKind.Withdrawn => $"{ClaimFormat.WithdrawnEmoji} {ClaimFormat.WithdrawnText}",
            _ => throw new DomainException(ErrorCode.InvalidInput, Texts.ClosingKindMissing),
        };
        MessageSpan span = new() { Offset = 0, Length = text.Length, Style = MessageStyle.Bold };

        return new() { Text = text, Spans = [span] };
    }

    private static IReadOnlyList<string> FormatSpecifics(ClaimDetails details)
    {
        string zone = FormatZone(details.Zone);
        string branch = ReadRequiredValue(details.Branch, Texts.BranchEmpty);

        return
        [
            FormatField($"{ClaimFormat.ZoneEmoji} {ClaimFormat.ZoneLabel}", zone),
            FormatField($"{ClaimFormat.BranchEmoji} {ClaimFormat.BranchLabel}", branch),
            .. FormatOptionalField($"{ClaimFormat.ContractsEmoji} {ClaimFormat.ContractsLabel}", details.Contracts),
            .. FormatOptionalField($"{ClaimFormat.DecisionsEmoji} {ClaimFormat.DecisionsLabel}", details.Decisions),
            .. FormatOptionalField($"{ClaimFormat.RoadmapEmoji} {ClaimFormat.RoadmapLabel}", details.RoadmapItems),
        ];
    }

    private static MessageSpan BuildContextSpan(string headline, string context)
    {
        return new()
        {
            Offset = headline.Length + ParagraphBreak.Length,
            Length = context.Length,
            Style = MessageStyle.Italic,
        };
    }

    private static IEnumerable<MessageSpan> BuildLabelSpans(IReadOnlyList<string> lines, int start)
    {
        int offset = start;
        foreach (string line in lines)
        {
            int labelLength = line.IndexOf(ClaimFormat.LabelSeparator) + 1;
            yield return new() { Offset = offset, Length = labelLength, Style = MessageStyle.Bold };
            offset += line.Length + 1;
        }
    }

    private static IReadOnlyList<string> FormatContext(string context)
    {
        string collapsed = SingleLineText.NormalizeSpaces(context);
        if (collapsed.Length > ContextMaximumLength)
        {
            string message = Texts.FormatText(Texts.ContextTooLong, ContextMaximumLength);
            throw new DomainException(ErrorCode.InvalidInput, message);
        }

        return collapsed.Length == 0 ? [] : [FormatField($"{ClaimFormat.ContextEmoji} {ClaimFormat.ContextLabel}", collapsed)];
    }

    private static string FormatZone(IReadOnlyList<string> zone)
    {
        IReadOnlyList<string> paths = SingleLineText.NormalizeItems(zone);
        if (paths.Count == 0)
        {
            throw new DomainException(ErrorCode.InvalidInput, Texts.ZoneEmpty);
        }

        string? invalidPath = paths.FirstOrDefault(x => RepositoryPath.Normalize(x) is null);
        if (invalidPath is not null)
        {
            string message = Texts.FormatText(Texts.ZonePathInvalid, invalidPath);
            throw new DomainException(ErrorCode.InvalidInput, message);
        }

        IReadOnlyList<string> normalizedPaths = RepositoryPath.NormalizeAll(paths);
        string? maskedPath = normalizedPaths.FirstOrDefault(RepositoryPath.HasMask);
        if (maskedPath is not null)
        {
            string message = Texts.FormatText(Texts.ZonePathMasked, maskedPath);
            throw new DomainException(ErrorCode.InvalidInput, message);
        }

        return FormatItems(normalizedPaths);
    }

    private static IReadOnlyList<string> FormatOptionalField(string label, IReadOnlyList<string> values)
    {
        IReadOnlyList<string> items = SingleLineText.NormalizeItems(values);
        if (items.Count == 0)
        {
            return [];
        }

        string value = FormatItems(items);

        return [FormatField(label, value)];
    }

    private static string FormatItems(IReadOnlyList<string> items)
    {
        // Кома всередині значення розпалася б під час розбору на два чужі значення.
        string? brokenItem = items.FirstOrDefault(x => x.Contains(ClaimFormat.ItemSeparator));
        if (brokenItem is not null)
        {
            string message = Texts.FormatText(Texts.ItemHasComma, brokenItem);
            throw new DomainException(ErrorCode.InvalidInput, message);
        }

        return string.Join($"{ClaimFormat.ItemSeparator} ", items);
    }

    private static string FormatField(string label, string value)
    {
        return $"{label}{ClaimFormat.LabelSeparator} {value}";
    }

    private static string ReadRequiredValue(string value, string emptyMessage)
    {
        string collapsed = SingleLineText.NormalizeSpaces(value);

        return collapsed.Length > 0 ? collapsed : throw new DomainException(ErrorCode.InvalidInput, emptyMessage);
    }
}
