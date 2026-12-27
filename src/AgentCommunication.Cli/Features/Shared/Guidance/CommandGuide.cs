using System.Globalization;
using AgentCommunication.Cli.Features.Shared.Sessions;
using AgentCommunication.Cli.Resources;

namespace AgentCommunication.Cli.Features.Shared.Guidance;

internal sealed class CommandGuide : ICommandGuide
{
    private readonly string _programCall;

    public CommandGuide(IProgramCallBuilder programCallBuilder)
    {
        _programCall = programCallBuilder.BuildCall();
    }

    public string BuildClaimLine(string sessionId)
    {
        return BuildLine(CommandNames.Claim, sessionId, Texts.ClaimArguments);
    }

    public string BuildCloseLine(string sessionId)
    {
        return BuildLine(CommandNames.Close, sessionId, Texts.CloseArguments);
    }

    public string BuildListLine(string sessionId)
    {
        return BuildLine(CommandNames.Claims, sessionId, string.Empty);
    }

    public string BuildReplyLine(string sessionId)
    {
        return BuildLine(CommandNames.Reply, sessionId, Texts.ReplyArguments);
    }

    public string BuildReplyLineTo(string sessionId, long messageId)
    {
        string arguments = Texts.Format(Texts.ReplyToArguments, messageId);

        return BuildLine(CommandNames.Reply, sessionId, arguments);
    }

    public string BuildInboxLine(string sessionId)
    {
        return BuildLine(CommandNames.Inbox, sessionId, string.Empty);
    }

    public string BuildImageLine(string sessionId, long messageId)
    {
        return BuildMessageLine(CommandNames.Image, sessionId, messageId);
    }

    public string BuildFileLine(string sessionId, long messageId)
    {
        return BuildMessageLine(CommandNames.File, sessionId, messageId);
    }

    public string BuildOrchestratorLine(string sessionId)
    {
        return BuildLine(CommandNames.Orchestrator, sessionId, string.Empty);
    }

    private string BuildMessageLine(string command, string sessionId, long messageId)
    {
        string arguments = messageId.ToString(CultureInfo.InvariantCulture);

        return BuildLine(command, sessionId, arguments);
    }

    private string BuildLine(string command, string sessionId, string arguments)
    {
        return $"{_programCall} {command} {SessionOption.Name} {sessionId} {arguments}".TrimEnd();
    }
}
