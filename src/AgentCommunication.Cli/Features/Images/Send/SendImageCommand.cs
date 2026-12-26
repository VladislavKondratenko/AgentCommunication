using AgentCommunication.Cli.Features.Shared.Arguments;
using AgentCommunication.Cli.Features.Shared.Commands;
using AgentCommunication.Cli.Features.Shared.Guidance;
using AgentCommunication.Cli.Features.Shared.Sessions;
using AgentCommunication.Cli.Resources;
using AgentCommunication.Protocol.Agents;

namespace AgentCommunication.Cli.Features.Images.Send;

internal sealed class SendImageCommand : ICommand
{
    private readonly IArgumentParser _parser;
    private readonly IMessageIdParser _idParser;
    private readonly ISendImageArgumentsValidator _validator;
    private readonly IAgentSessionProvider _sessionProvider;
    private readonly IProcessEnvironment _environment;
    private readonly IAgentHost _host;

    public SendImageCommand(
        IArgumentParser parser,
        IMessageIdParser idParser,
        ISendImageArgumentsValidator validator,
        IAgentSessionProvider sessionProvider,
        IProcessEnvironment environment,
        IAgentHost host)
    {
        _parser = parser;
        _idParser = idParser;
        _validator = validator;
        _sessionProvider = sessionProvider;
        _environment = environment;
        _host = host;
    }

    public string Name => CommandNames.SendImage;

    public async ValueTask<CommandResult> RunAsync(IReadOnlyList<string> arguments, CancellationToken cancellationToken)
    {
        ParsedArguments parsed = _parser.Parse(arguments, SendImageOptions.Schema);
        _validator.Validate(parsed);
        string? replyTo = parsed.FindValue(SendImageOptions.ReplyTo);
        long? replyToId = replyTo is null ? null : _idParser.Parse(replyTo);
        string path = parsed.GetValue(SendImageOptions.File);

        // Фоновий процес має власну поточну теку, тож відносний шлях розкриває команда.
        SendImageRequest request = new()
        {
            Session = _sessionProvider.GetSession(parsed),
            FilePath = Path.GetFullPath(path, _environment.CurrentFolder),
            Caption = parsed.GetValue(SendImageOptions.Caption),
            ReplyToId = replyToId,
        };
        await _host.SendImageAsync(request, cancellationToken);

        return new() { ExitCode = ExitCodes.Success, Output = Texts.ImageSent };
    }
}
