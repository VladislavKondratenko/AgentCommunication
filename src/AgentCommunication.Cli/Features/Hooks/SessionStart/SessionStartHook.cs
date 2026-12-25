using AgentCommunication.Cli.Features.Hooks.Contract;
using AgentCommunication.Cli.Features.Shared.Inbox;
using AgentCommunication.Cli.Features.Shared.Sessions;
using AgentCommunication.Cli.Resources;
using AgentCommunication.Protocol.Agents;
using AgentCommunication.Protocol.Updates;

namespace AgentCommunication.Cli.Features.Hooks.SessionStart;

internal sealed class SessionStartHook : IHook
{
    private const char LineBreak = '\n';

    private readonly IAgentHost _host;
    private readonly ISessionGuideBuilder _guideBuilder;
    private readonly IForeignClaimsReader _claimsReader;
    private readonly IInboxFormatter _formatter;
    private readonly ISessionLinkProvider _linkProvider;
    private readonly IVersionNews _versionNews;

    public SessionStartHook(
        IAgentHost host,
        ISessionGuideBuilder guideBuilder,
        IForeignClaimsReader claimsReader,
        IInboxFormatter formatter,
        ISessionLinkProvider linkProvider,
        IVersionNews versionNews)
    {
        _host = host;
        _guideBuilder = guideBuilder;
        _claimsReader = claimsReader;
        _formatter = formatter;
        _linkProvider = linkProvider;
        _versionNews = versionNews;
    }

    public string Name => "session-start";

    public string EventName => "SessionStart";

    public TimeSpan TimeLimit => HookTimeLimits.SessionStart;

    public bool IsFailureReported => true;

    public async ValueTask<string?> FindContextAsync(HookInput input, CancellationToken cancellationToken)
    {
        // Для непідключеного репозиторію тут виняток ProjectNotFound, тож у ньому хук мовчить.
        SessionLink? link = _linkProvider.FindLink();
        AgentSession session = input.MapToAgentSession(link);
        // Повідомлення читаються останніми: прочитане зникає з черги, і збій після читання його загубив би.
        string? claimText = await _claimsReader.FindTextAsync(session, cancellationToken);
        IReadOnlyList<InboxMessage> messages = await _host.ReadNewMessagesAsync(session, cancellationToken);
        string guide = _guideBuilder.BuildGuide(session.SessionId);

        List<string> parts = [guide];
        if (_versionNews.FindNewVersion() is string newVersion)
        {
            string updateAdvice = Texts.Format(Texts.UpdateAdvice, newVersion);
            parts.Add(updateAdvice);
        }

        if (messages.Count > 0)
        {
            string messageText = _formatter.FormatMessages(messages, session.SessionId);
            parts.Add(messageText);
        }

        if (claimText is not null)
        {
            parts.Add(claimText);
        }

        return string.Join(LineBreak, parts);
    }
}
