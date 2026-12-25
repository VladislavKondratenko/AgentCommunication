using AgentCommunication.Cli.Features.Hooks.Contract;
using AgentCommunication.Cli.Features.Shared.Inbox;
using AgentCommunication.Cli.Features.Shared.Sessions;
using AgentCommunication.Domain.Claims;
using AgentCommunication.Protocol.Agents;

namespace AgentCommunication.Cli.Features.Hooks.Prompt;

internal sealed class PromptHook : IHook
{
    private const char LineBreak = '\n';

    private readonly IAgentHost _host;
    private readonly IClaimReminderBuilder _reminderBuilder;
    private readonly IInboxFormatter _formatter;
    private readonly ISessionLinkProvider _linkProvider;

    public PromptHook(
        IAgentHost host,
        IClaimReminderBuilder reminderBuilder,
        IInboxFormatter formatter,
        ISessionLinkProvider linkProvider)
    {
        _host = host;
        _reminderBuilder = reminderBuilder;
        _formatter = formatter;
        _linkProvider = linkProvider;
    }

    public string Name => "prompt";

    public string EventName => "UserPromptSubmit";

    public TimeSpan TimeLimit => HookTimeLimits.DuringWork;

    public bool IsFailureReported => true;

    public async ValueTask<string?> FindContextAsync(HookInput input, CancellationToken cancellationToken)
    {
        // Для непідключеного репозиторію тут виняток ProjectNotFound, тож у ньому хук мовчить.
        SessionLink? link = _linkProvider.FindLink();
        AgentSession session = input.MapToAgentSession(link);
        // Повідомлення читаються останніми: прочитане зникає з черги, і збій після читання його загубив би.
        IReadOnlyList<Claim> ownClaims = await _host.GetOwnClaimsAsync(session, cancellationToken);
        IReadOnlyList<InboxMessage> messages = await _host.ReadNewMessagesAsync(session, cancellationToken);

        List<string> parts = [];
        if (ownClaims.Count == 0)
        {
            string reminder = _reminderBuilder.BuildReminder(session.SessionId);
            parts.Add(reminder);
        }

        if (messages.Count > 0)
        {
            string messageText = _formatter.FormatMessages(messages, session.SessionId);
            parts.Add(messageText);
        }

        return parts.Count == 0 ? null : string.Join(LineBreak, parts);
    }
}
