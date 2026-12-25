using AgentCommunication.Cli.Features.Shared.Arguments;
using AgentCommunication.Cli.Features.Shared.Commands;
using AgentCommunication.Cli.Features.Shared.Guidance;
using AgentCommunication.Cli.Features.Shared.Inbox;
using AgentCommunication.Cli.Features.Shared.Sessions;
using AgentCommunication.Cli.Resources;
using AgentCommunication.Protocol.Agents;

namespace AgentCommunication.Cli.Features.Messages.Wait;

internal sealed class WaitCommand : ICommand
{
    private const char LineBreak = '\n';

    private static readonly ArgumentSchema Schema = new() { Options = [SessionOption.Definition] };

    private readonly IArgumentParser _parser;
    private readonly IAgentSessionProvider _sessionProvider;
    private readonly IMessageWaiter _waiter;
    private readonly IInboxFormatter _formatter;
    private readonly ICommandGuide _guide;

    public WaitCommand(
        IArgumentParser parser,
        IAgentSessionProvider sessionProvider,
        IMessageWaiter waiter,
        IInboxFormatter formatter,
        ICommandGuide guide)
    {
        _parser = parser;
        _sessionProvider = sessionProvider;
        _waiter = waiter;
        _formatter = formatter;
        _guide = guide;
    }

    public string Name => CommandNames.Wait;

    public async ValueTask<CommandResult> RunAsync(IReadOnlyList<string> arguments, CancellationToken cancellationToken)
    {
        ParsedArguments parsed = _parser.Parse(arguments, Schema);
        AgentSession session = _sessionProvider.GetSession(parsed);
        string sessionId = session.SessionId;

        IReadOnlyList<InboxMessage> messages = await _waiter.WaitAsync(session, cancellationToken);
        string text = messages.Count == 0 ? Texts.WaitEmpty : _formatter.FormatMessages(messages, sessionId);
        string waitLine = _guide.BuildWaitLine(sessionId);
        string waitHint = Texts.Format(Texts.WaitHint, waitLine);

        return new() { ExitCode = ExitCodes.Success, Output = string.Join(LineBreak, [text, waitHint]) };
    }
}
