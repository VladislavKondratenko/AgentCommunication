using AgentCommunication.Cli.Features.Shared.Arguments;
using AgentCommunication.Cli.Features.Shared.Commands;
using AgentCommunication.Cli.Features.Shared.Guidance;
using AgentCommunication.Cli.Features.Shared.Sessions;
using AgentCommunication.Cli.Resources;
using AgentCommunication.Protocol.Agents;

namespace AgentCommunication.Cli.Features.Messages.Reply;

internal sealed class ReplyCommand : ICommand
{
    private readonly IArgumentParser _parser;
    private readonly IMessageIdParser _idParser;
    private readonly IReplyTextValidator _validator;
    private readonly IAgentSessionProvider _sessionProvider;
    private readonly IAgentHost _host;

    public ReplyCommand(
        IArgumentParser parser,
        IMessageIdParser idParser,
        IReplyTextValidator validator,
        IAgentSessionProvider sessionProvider,
        IAgentHost host)
    {
        _parser = parser;
        _idParser = idParser;
        _validator = validator;
        _sessionProvider = sessionProvider;
        _host = host;
    }

    public string Name => CommandNames.Reply;

    private static ArgumentSchema Schema => new()
    {
        Options = [SessionOption.Definition],
        Positionals = [Texts.PositionalMessageId, Texts.PositionalReplyText],
    };

    public async ValueTask<CommandResult> RunAsync(IReadOnlyList<string> arguments, CancellationToken cancellationToken)
    {
        ParsedArguments parsed = _parser.Parse(arguments, Schema);
        long messageId = _idParser.Parse(parsed.Positionals[0]);
        string text = parsed.Positionals[1];
        _validator.Validate(text);

        ReplyRequest request = new()
        {
            Session = _sessionProvider.GetSession(parsed),
            MessageId = messageId,
            Text = text,
        };
        await _host.SendReplyAsync(request, cancellationToken);

        return new() { ExitCode = ExitCodes.Success, Output = Texts.Format(Texts.ReplySent, messageId) };
    }
}
