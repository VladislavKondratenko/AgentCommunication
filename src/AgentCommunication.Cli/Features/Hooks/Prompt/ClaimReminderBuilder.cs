using AgentCommunication.Cli.Features.Shared.Guidance;
using AgentCommunication.Cli.Resources;

namespace AgentCommunication.Cli.Features.Hooks.Prompt;

internal sealed class ClaimReminderBuilder : IClaimReminderBuilder
{
    private readonly ICommandGuide _guide;

    public ClaimReminderBuilder(ICommandGuide guide)
    {
        _guide = guide;
    }

    public string BuildReminder(string sessionId)
    {
        string claimLine = _guide.BuildClaimLine(sessionId);

        return Texts.Format(Texts.PromptReminder, claimLine);
    }
}
