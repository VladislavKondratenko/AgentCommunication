using AgentCommunication.Cli.Features.Shared.Arguments;
using AgentCommunication.Cli.Features.Shared.Commands;
using AgentCommunication.Cli.Features.Shared.Guidance;
using AgentCommunication.Cli.Features.Shared.Sessions;
using AgentCommunication.Cli.Resources;
using AgentCommunication.Protocol.Agents;

namespace AgentCommunication.Cli.Features.Images.Download;

internal sealed class ImageCommand : ICommand
{
    private const char LineBreak = '\n';

    private readonly IArgumentParser _parser;
    private readonly IMessageIdParser _idParser;
    private readonly IAgentSessionProvider _sessionProvider;
    private readonly IAgentHost _host;

    public ImageCommand(
        IArgumentParser parser, IMessageIdParser idParser, IAgentSessionProvider sessionProvider, IAgentHost host)
    {
        _parser = parser;
        _idParser = idParser;
        _sessionProvider = sessionProvider;
        _host = host;
    }

    public string Name => CommandNames.Image;

    private static ArgumentSchema Schema => new()
    {
        Options = [SessionOption.Definition],
        Positionals = [Texts.PositionalMessageId],
    };

    public async ValueTask<CommandResult> RunAsync(IReadOnlyList<string> arguments, CancellationToken cancellationToken)
    {
        ParsedArguments parsed = _parser.Parse(arguments, Schema);
        long messageId = _idParser.Parse(parsed.Positionals[0]);

        AttachmentRequest request = new() { Session = _sessionProvider.GetSession(parsed), MessageId = messageId };
        string path = await _host.DownloadImageAsync(request, cancellationToken);

        return new() { ExitCode = ExitCodes.Success, Output = $"{path}{LineBreak}{Texts.ImageOpenAdvice}" };
    }
}
