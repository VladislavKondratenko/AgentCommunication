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
    private readonly IReplyArgumentsValidator _validator;
    private readonly IAgentSessionProvider _sessionProvider;
    private readonly IAgentHost _host;

    public ReplyCommand(
        IArgumentParser parser,
        IMessageIdParser idParser,
        IReplyArgumentsValidator validator,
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

    public async ValueTask<CommandResult> RunAsync(IReadOnlyList<string> arguments, CancellationToken cancellationToken)
    {
        ParsedArguments parsed = _parser.Parse(arguments, ReplyOptions.Schema);
        _validator.Validate(parsed);
        long messageId = _idParser.Parse(parsed.Positionals[0]);

        ReplyRequest request = new()
        {
            Session = _sessionProvider.GetSession(parsed),
            MessageId = messageId,
            Text = parsed.Positionals[1],
            IsAgreement = parsed.HasOption(ReplyOptions.Agreed),
            IsQuestion = parsed.HasOption(ReplyOptions.Question),
        };
        await _host.SendReplyAsync(request, cancellationToken);

        return new() { ExitCode = ExitCodes.Success, Output = Texts.Format(Texts.ReplySent, messageId) };
    }
}
