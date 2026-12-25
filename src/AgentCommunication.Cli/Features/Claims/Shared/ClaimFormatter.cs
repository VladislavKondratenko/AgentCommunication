using System.Globalization;
using AgentCommunication.Cli.Features.Shared.ForeignText;
using AgentCommunication.Cli.Resources;
using AgentCommunication.Domain.Claims;

namespace AgentCommunication.Cli.Features.Claims.Shared;

internal sealed class ClaimFormatter : IClaimFormatter
{
    private const string ItemSeparator = ", ";
    private const char LineBreak = '\n';

    private readonly IForeignTextFormatter _foreignText;

    public ClaimFormatter(IForeignTextFormatter foreignText)
    {
        _foreignText = foreignText;
    }

    public string FormatClaim(Claim claim)
    {
        IReadOnlyList<ForeignField> fields = BuildFields(claim);
        string header = FormatHeader(claim);
        string block = _foreignText.FormatBlock(fields);

        return string.Join(LineBreak, [header, block]);
    }

    public string FormatOverlap(ClaimOverlap overlap, long ownClaimId)
    {
        IEnumerable<string> kinds = overlap.Kinds.Select(FormatKind);
        string kindList = string.Join(ItemSeparator, kinds);
        // Черговість задає id повідомлення (X8).
        string template = overlap.Other.Id < ownClaimId ? Texts.OverlapEarlier : Texts.OverlapLater;
        string headline = Texts.Format(template, kindList);

        IReadOnlyList<ForeignField> otherFields = BuildFields(overlap.Other);
        IReadOnlyList<ForeignField> sharedFields = BuildField(Texts.FieldShared, overlap.SharedItems);
        string header = FormatHeader(overlap.Other);
        string block = _foreignText.FormatBlock([.. otherFields, .. sharedFields]);

        return string.Join(LineBreak, [headline, header, block]);
    }

    private static string FormatHeader(Claim claim)
    {
        string time = claim.SentAt.UtcDateTime.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
        string stale = claim.IsStale ? Texts.ClaimStale : string.Empty;
        string edited = claim.IsEdited ? Texts.ClaimEdited : string.Empty;

        string header = Texts.Format(Texts.ClaimHeader, claim.Id, claim.AuthorId, time);

        return $"{header}{edited}{stale}";
    }

    private static IReadOnlyList<ForeignField> BuildFields(Claim claim)
    {
        ClaimDetails details = claim.Details;
        IReadOnlyList<string> context = details.Context.Length == 0 ? [] : [details.Context];

        return
        [
            .. BuildField(Texts.FieldAuthor, [claim.AuthorName]),
            .. BuildField(Texts.FieldSummary, [details.Summary]),
            .. BuildField(Texts.FieldContext, context),
            .. BuildField(Texts.FieldZone, details.Zone),
            .. BuildField(Texts.FieldBranch, [details.Branch]),
            .. BuildField(Texts.FieldContracts, details.Contracts),
            .. BuildField(Texts.FieldDecisions, details.Decisions),
            .. BuildField(Texts.FieldRoadmap, details.RoadmapItems),
        ];
    }

    private static IReadOnlyList<ForeignField> BuildField(string label, IReadOnlyList<string> values)
    {
        return values.Count == 0 ? [] : [new() { Label = label, Text = string.Join(ItemSeparator, values) }];
    }

    private static string FormatKind(OverlapKind kind)
    {
        return kind switch
        {
            OverlapKind.File => Texts.OverlapFile,
            OverlapKind.Contract => Texts.OverlapContract,
            OverlapKind.Decision => Texts.OverlapDecision,
            OverlapKind.RoadmapItem => Texts.OverlapRoadmap,
            _ => Texts.OverlapUnknown,
        };
    }
}
