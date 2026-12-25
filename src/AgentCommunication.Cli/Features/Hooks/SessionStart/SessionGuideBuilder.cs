using AgentCommunication.Cli.Features.Shared.Guidance;
using AgentCommunication.Cli.Resources;

namespace AgentCommunication.Cli.Features.Hooks.SessionStart;

internal sealed class SessionGuideBuilder : ISessionGuideBuilder
{
    private const char Space = ' ';

    private readonly ICommandGuide _guide;
    private readonly ISkillPathFinder _skillPathFinder;

    public SessionGuideBuilder(ICommandGuide guide, ISkillPathFinder skillPathFinder)
    {
        _guide = guide;
        _skillPathFinder = skillPathFinder;
    }

    public string BuildGuide(string sessionId)
    {
        string skillAdvice = BuildSkillAdvice();
        string claimLine = _guide.BuildClaimLine(sessionId);
        string closeLine = _guide.BuildCloseLine(sessionId);
        string listLine = _guide.BuildListLine(sessionId);
        string replyLine = _guide.BuildReplyLine(sessionId);
        string inboxLine = _guide.BuildInboxLine(sessionId);
        string orchestratorLine = _guide.BuildOrchestratorLine(sessionId);

        return Texts.Format(
            Texts.SessionGuide,
            sessionId,
            claimLine,
            closeLine,
            listLine,
            replyLine,
            inboxLine,
            skillAdvice,
            orchestratorLine);
    }

    private string BuildSkillAdvice()
    {
        string? path = _skillPathFinder.FindPath();
        if (path is null)
        {
            return Texts.SkillAdvice;
        }

        string pathAdvice = Texts.Format(Texts.SkillPathAdvice, path);
        return string.Join(Space, [Texts.SkillAdvice, pathAdvice]);
    }
}
