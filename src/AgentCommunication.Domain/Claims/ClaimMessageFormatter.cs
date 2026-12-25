using AgentCommunication.Domain.Errors;
using AgentCommunication.Domain.Messages;
using AgentCommunication.Domain.Resources;

namespace AgentCommunication.Domain.Claims;

internal sealed class ClaimMessageFormatter : IClaimMessageFormatter
{
    private const char LineBreak = '\n';

    public string FormatClaim(ClaimDetails details)
    {
        string summary = ReadRequiredValue(details.Summary, Texts.SummaryEmpty);
        string zone = FormatZone(details.Zone);
        string branch = ReadRequiredValue(details.Branch, Texts.BranchEmpty);

        List<string> lines =
        [
            FormatField(ClaimFormat.SummaryLabel, summary),
            FormatField(ClaimFormat.ZoneLabel, zone),
            FormatField(ClaimFormat.BranchLabel, branch),
            .. FormatOptionalField(ClaimFormat.ContractsLabel, details.Contracts),
            .. FormatOptionalField(ClaimFormat.DecisionsLabel, details.Decisions),
            .. FormatOptionalField(ClaimFormat.RoadmapLabel, details.RoadmapItems),
        ];

        return string.Join(LineBreak, lines);
    }

    public string FormatClosing(ClaimClosingKind kind)
    {
        return kind switch
        {
            ClaimClosingKind.Done => ClaimFormat.DoneText,
            ClaimClosingKind.Withdrawn => ClaimFormat.WithdrawnText,
            _ => throw new DomainException(ErrorCode.InvalidInput, Texts.ClosingKindMissing),
        };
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
