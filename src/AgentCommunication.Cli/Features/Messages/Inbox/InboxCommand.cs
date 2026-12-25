using AgentCommunication.Cli.Features.Shared.Arguments;
using AgentCommunication.Cli.Features.Shared.Commands;
using AgentCommunication.Cli.Features.Shared.Guidance;
using AgentCommunication.Cli.Features.Shared.Inbox;
using AgentCommunication.Cli.Features.Shared.Sessions;
using AgentCommunication.Cli.Resources;
using AgentCommunication.Protocol.Agents;

namespace AgentCommunication.Cli.Features.Messages.Inbox;

internal sealed class InboxCommand : ICommand
{
    private static readonly ArgumentSchema Schema = new() { Options = [SessionOption.Definition] };

    private readonly IArgumentParser _parser;
    private readonly IAgentSessionProvider _sessionProvider;
    private readonly IAgentHost _host;
    private readonly IInboxFormatter _formatter;

    public InboxCommand(
        IArgumentParser parser, IAgentSessionProvider sessionProvider, IAgentHost host, IInboxFormatter formatter)
    {
        _parser = parser;
        _sessionProvider = sessionProvider;
        _host = host;
        _formatter = formatter;
    }

    public string Name => CommandNames.Inbox;

    public async ValueTask<CommandResult> RunAsync(IReadOnlyList<string> arguments, CancellationToken cancellationToken)
    {
        ParsedArguments parsed = _parser.Parse(arguments, Schema);
        AgentSession session = _sessionProvider.GetSession(parsed);

        IReadOnlyList<InboxMessage> messages = await _host.ReadNewMessagesAsync(session, cancellationToken);
        string output = messages.Count == 0 ? Texts.InboxEmpty : _formatter.FormatMessages(messages, session.SessionId);

        return new() { ExitCode = ExitCodes.Success, Output = output };
    }
}
