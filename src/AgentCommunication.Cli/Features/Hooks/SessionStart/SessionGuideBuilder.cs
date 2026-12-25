using AgentCommunication.Cli.Features.Shared.Guidance;
using AgentCommunication.Cli.Resources;

namespace AgentCommunication.Cli.Features.Hooks.SessionStart;

internal sealed class SessionGuideBuilder : ISessionGuideBuilder
{
    private readonly ICommandGuide _guide;

    public SessionGuideBuilder(ICommandGuide guide)
    {
        _guide = guide;
    }

    public string BuildGuide(string sessionId)
    {
        string claimLine = _guide.BuildClaimLine(sessionId);
        string closeLine = _guide.BuildCloseLine(sessionId);
        string listLine = _guide.BuildListLine(sessionId);
        string replyLine = _guide.BuildReplyLine(sessionId);
        string waitLine = _guide.BuildWaitLine(sessionId);

        return Texts.Format(Texts.SessionGuide, sessionId, claimLine, closeLine, listLine, replyLine, waitLine);
    }
}
