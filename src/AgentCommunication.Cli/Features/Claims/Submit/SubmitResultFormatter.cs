using AgentCommunication.Cli.Features.Shared.Claims;
using AgentCommunication.Cli.Features.Shared.Guidance;
using AgentCommunication.Cli.Resources;
using AgentCommunication.Protocol.Agents;

namespace AgentCommunication.Cli.Features.Claims.Submit;

internal sealed class SubmitResultFormatter : ISubmitResultFormatter
{
    private const char LineBreak = '\n';

    private readonly IClaimFormatter _claimFormatter;
    private readonly ICommandGuide _guide;

    public SubmitResultFormatter(IClaimFormatter claimFormatter, ICommandGuide guide)
    {
        _claimFormatter = claimFormatter;
        _guide = guide;
    }

    public string FormatResult(SubmitClaimResult result, string sessionId)
    {
        string headline = Texts.Format(Texts.SubmitSent, result.ClaimId);
        if (result.AreOverlapsKnown is false)
        {
            string listLine = _guide.BuildListLine(sessionId);
            string warning = Texts.Format(Texts.SubmitOverlapsUnknown, listLine);

            return string.Join(LineBreak, [headline, warning]);
        }

        if (result.Overlaps.Count == 0)
        {
            return string.Join(LineBreak, [headline, Texts.SubmitNoOverlaps]);
        }

        string replyLine = _guide.BuildReplyLine(sessionId);
        string advice = Texts.Format(Texts.SubmitOverlaps, replyLine);
        IEnumerable<string> overlaps = result.Overlaps
            .OrderBy(x => x.Other.Id)
            .Select(x => _claimFormatter.FormatOverlap(x, result.ClaimId));

        return string.Join(LineBreak, [headline, advice, .. overlaps]);
    }
}
