using System.Globalization;
using AgentCommunication.Cli.Features.Shared.Arguments;
using AgentCommunication.Cli.Features.Shared.Commands;
using AgentCommunication.Cli.Features.Shared.Guidance;
using AgentCommunication.Cli.Features.Shared.Sessions;
using AgentCommunication.Cli.Resources;
using AgentCommunication.Protocol.Agents;

namespace AgentCommunication.Cli.Features.Images.Download;

internal sealed class FileCommand : ICommand
{
    private const char LineBreak = '\n';

    private readonly IArgumentParser _parser;
    private readonly IMessageIdParser _idParser;
    private readonly IAgentSessionProvider _sessionProvider;
    private readonly IAgentHost _host;

    public FileCommand(
        IArgumentParser parser, IMessageIdParser idParser, IAgentSessionProvider sessionProvider, IAgentHost host)
    {
        _parser = parser;
        _idParser = idParser;
        _sessionProvider = sessionProvider;
        _host = host;
    }

    public string Name => CommandNames.File;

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
        DownloadedFile file = await _host.DownloadFileAsync(request, cancellationToken);

        // Самого вмісту у виводі немає: у файлі може бути секрет (X59).
        return new() { ExitCode = ExitCodes.Success, Output = FormatFile(file) };
    }

    // Файл могли підмінити вже після згоди: чи було так, знає лише агент, що її бачив.
    private static string FormatFile(DownloadedFile file)
    {
        string output = $"{file.Path}{LineBreak}{Texts.FileOpenAdvice}";
        if (file.EditedAt is not DateTimeOffset editedAt)
        {
            return output;
        }

        string time = editedAt.UtcDateTime.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
        string warning = Texts.Format(Texts.FileChangedAdvice, time);
        return $"{output}{LineBreak}{warning}";
    }
}
