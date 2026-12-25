using AgentCommunication.Cli.Features.Hooks.Contract;
using AgentCommunication.Cli.Features.Shared.Inbox;
using AgentCommunication.Cli.Features.Shared.Sessions;
using AgentCommunication.Protocol.Agents;

namespace AgentCommunication.Cli.Features.Hooks.PostEdit;

internal sealed class PostEditHook : IHook
{
    private readonly IAgentHost _host;
    private readonly IInboxFormatter _formatter;
    private readonly ISessionLinkProvider _linkProvider;

    public PostEditHook(IAgentHost host, IInboxFormatter formatter, ISessionLinkProvider linkProvider)
    {
        _host = host;
        _formatter = formatter;
        _linkProvider = linkProvider;
    }

    public string Name => "post-edit";

    public string EventName => "PostToolUse";

    public TimeSpan TimeLimit => HookTimeLimits.DuringWork;

    public bool IsFailureReported => false;

    public async ValueTask<string?> FindContextAsync(HookInput input, CancellationToken cancellationToken)
    {
        // Прочитане зникає з черги: повідомлення, показане сабагентові, головний чат уже не побачив би.
        if (input.AgentId is not null)
        {
            return null;
        }

        SessionLink? link = _linkProvider.FindLink();
        AgentSession session = input.MapToAgentSession(link);
        IReadOnlyList<InboxMessage> messages = await _host.ReadNewMessagesAsync(session, cancellationToken);

        return messages.Count == 0 ? null : _formatter.FormatMessages(messages, session.SessionId);
    }
}
