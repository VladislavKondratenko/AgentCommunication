using AgentCommunication.Cli.Features.Hooks.Contract;
using AgentCommunication.Cli.Features.Shared.Inbox;
using AgentCommunication.Protocol.Agents;

namespace AgentCommunication.Cli.Features.Hooks.SessionStart;

internal sealed class SessionStartHook : IHook
{
    private const char LineBreak = '\n';

    private readonly IAgentHost _host;
    private readonly ISessionGuideBuilder _guideBuilder;
    private readonly IInboxFormatter _formatter;

    public SessionStartHook(IAgentHost host, ISessionGuideBuilder guideBuilder, IInboxFormatter formatter)
    {
        _host = host;
        _guideBuilder = guideBuilder;
        _formatter = formatter;
    }

    public string Name => "session-start";

    public string EventName => "SessionStart";

    public TimeSpan TimeLimit => HookTimeLimits.SessionStart;

    public bool IsFailureReported => true;

    public async ValueTask<string?> FindContextAsync(HookInput input, CancellationToken cancellationToken)
    {
        // Для непідключеного репозиторію тут виняток ProjectNotFound, тож у ньому хук мовчить.
        AgentSession session = input.MapToAgentSession();
        IReadOnlyList<InboxMessage> messages = await _host.ReadNewMessagesAsync(session, cancellationToken);
        string guide = _guideBuilder.BuildGuide(session.SessionId);

        if (messages.Count == 0)
        {
            return guide;
        }

        string messageText = _formatter.FormatMessages(messages, session.SessionId);

        return string.Join(LineBreak, [guide, messageText]);
    }
}
