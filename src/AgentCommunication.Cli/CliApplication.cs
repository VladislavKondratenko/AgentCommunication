using System.Globalization;
using AgentCommunication.Cli.Features.Shared.Commands;
using AgentCommunication.Cli.Features.Shared.Errors;
using AgentCommunication.Cli.Features.Shared.Guidance;
using AgentCommunication.Cli.Resources;
using AgentCommunication.Domain.Errors;
using AgentCommunication.Protocol.Languages;

namespace AgentCommunication.Cli;

internal sealed class CliApplication : ICliApplication
{
    private const string HelpFlag = "--help";

    private readonly Lazy<IEnumerable<ICommand>> _commands;
    private readonly Lazy<ILanguagePreference> _languagePreference;
    private readonly IErrorDescriber _errorDescriber;

    public CliApplication(
        Lazy<IEnumerable<ICommand>> commands,
        Lazy<ILanguagePreference> languagePreference,
        IErrorDescriber errorDescriber)
    {
        _commands = commands;
        _languagePreference = languagePreference;
        _errorDescriber = errorDescriber;
    }

    public async ValueTask<CommandResult> RunAsync(IReadOnlyList<string> arguments, CancellationToken cancellationToken)
    {
        try
        {
            CultureInfo.CurrentUICulture = _languagePreference.Value.Culture;
            return await RunCoreAsync(arguments, cancellationToken);
        }
        catch (Exception exception)
        {
            string description = _errorDescriber.Describe(exception);
            // Хук завершується з 0 за будь-якої помилки: код 2 для Claude Code означав би заборону (A8).
            bool isHook = arguments is [CommandNames.Hook, ..];

            return new()
            {
                ExitCode = isHook ? ExitCodes.Success : GetExitCode(exception),
                Diagnostic = Texts.Format(Texts.Error, description),
            };
        }
    }

    private async ValueTask<CommandResult> RunCoreAsync(IReadOnlyList<string> arguments, CancellationToken cancellationToken)
    {
        if (arguments is [] or [HelpFlag] or [_, HelpFlag])
        {
            return new() { ExitCode = ExitCodes.Success, Output = Texts.Help };
        }

        ICommand command = FindCommand(arguments[0]);
        string[] commandArguments = [.. arguments.Skip(1)];

        return await command.RunAsync(commandArguments, cancellationToken);
    }

    private ICommand FindCommand(string name)
    {
        ICommand? command = _commands.Value.SingleOrDefault(x => x.Name == name);
        if (command is null)
        {
            string message = Texts.Format(Texts.CommandUnknown, name);
            throw new DomainException(ErrorCode.InvalidInput, message);
        }

        return command;
    }

    private static int GetExitCode(Exception exception)
    {
        ErrorCode code = exception is DomainException domainException ? domainException.Code : ErrorCode.Unknown;

        return code switch
        {
            ErrorCode.InvalidInput => ExitCodes.UsageError,
            ErrorCode.HostUnavailable or ErrorCode.NotConnected or ErrorCode.TelegramFailed => ExitCodes.Unavailable,
            _ => ExitCodes.Failure,
        };
    }
}
