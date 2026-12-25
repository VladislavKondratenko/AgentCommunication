using AgentCommunication.Cli.Features.Hooks.Contract;
using AgentCommunication.Cli.Features.Shared.Inbox;
using AgentCommunication.Cli.Features.Shared.Sessions;
using AgentCommunication.Domain.Claims;
using AgentCommunication.Domain.Errors;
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
        bool isClaimMissing = await IsClaimMissingAsync(session, cancellationToken);
        IReadOnlyList<InboxMessage> messages = await _host.ReadNewMessagesAsync(session, cancellationToken);

        List<string> parts = [];
        if (isClaimMissing)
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

    private async ValueTask<bool> IsClaimMissingAsync(AgentSession session, CancellationToken cancellationToken)
    {
        try
        {
            IReadOnlyList<Claim> ownClaims = await _host.GetOwnClaimsAsync(session, cancellationToken);
            return ownClaims.Count == 0;
        }
        catch (DomainException exception) when (exception.Code is ErrorCode.NotConnected)
        {
            // Без зв'язку власні заявки невідомі, тож пропозиції немає, а отримані раніше повідомлення однаково потрібні.
            return false;
        }
    }
}
