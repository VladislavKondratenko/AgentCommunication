using AgentCommunication.Cli.Features.Shared.Commands;
using AgentCommunication.Cli.Tests.Mocks;
using AgentCommunication.Domain.Errors;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Xunit;

namespace AgentCommunication.Cli.Tests;

public sealed class CliApplicationTests
{
    private readonly CliFixture _cli = new();

    [Theory(DisplayName = "Без аргументів і з --help друкується довідка, код 0")]
    [InlineData]
    [InlineData("--help")]
    [InlineData("claim", "--help")]
    public async Task RunAsync_WhenHelpIsRequested(params string[] arguments)
    {
        CommandResult result = await _cli.RunAsync(arguments);

        Assert.Equal(ExitCodes.Success, result.ExitCode);
        Assert.StartsWith("agentcomm", result.Output);
        Assert.Empty(result.Diagnostic);
    }

    [Theory(DisplayName = "Мову довідки визначає вибір людини (X27)")]
    [InlineData(CliFixture.Ukrainian, "Коди виходу")]
    [InlineData(CliFixture.English, "Exit codes")]
    public async Task RunAsync_WhenLanguageVaries(string cultureName, string expected)
    {
        _cli.SetLanguage(cultureName);

        CommandResult result = await _cli.RunAsync("--help");

        Assert.Contains(expected, result.Output);
    }

    [Theory(DisplayName = "Невідома команда, зокрема прибрана wait: її назва в stderr, код 2")]
    [InlineData("unknown")]
    [InlineData("wait")]
    public async Task RunAsync_WhenCommandIsUnknown(string unknownCommand)
    {
        CommandResult result = await _cli.RunAsync(unknownCommand);

        Assert.Equal(ExitCodes.UsageError, result.ExitCode);
        Assert.Contains(unknownCommand, result.Diagnostic);
        Assert.Empty(result.Output);
    }

    [Theory(DisplayName = "Причина відмови визначає код виходу, stdout лишається порожнім")]
    [InlineData(ErrorCode.InvalidInput, ExitCodes.UsageError)]
    [InlineData(ErrorCode.HostUnavailable, ExitCodes.Unavailable)]
    [InlineData(ErrorCode.NotConnected, ExitCodes.Unavailable)]
    [InlineData(ErrorCode.TelegramFailed, ExitCodes.Unavailable)]
    [InlineData(ErrorCode.ProjectNotFound, ExitCodes.Failure)]
    [InlineData(ErrorCode.LimitReached, ExitCodes.Failure)]
    [InlineData(ErrorCode.OrchestratorTaken, ExitCodes.Failure)]
    [InlineData(ErrorCode.DialogFinished, ExitCodes.Failure)]
    public async Task RunAsync_WhenHostRefuses(ErrorCode code, int expectedExitCode)
    {
        const string reason = "Причина відмови.";
        DomainException exception = new(code, reason);
        _cli.Host.GetActiveClaimsAsync(CliFixture.Session, Arg.Any<CancellationToken>()).ThrowsAsync(exception);

        CommandResult result = await _cli.RunAsync("claims");

        Assert.Equal(expectedExitCode, result.ExitCode);
        Assert.Contains(reason, result.Diagnostic);
        Assert.Empty(result.Output);
    }

    [Fact(DisplayName = "NotConnected: лише текст фонового процесу, бо він може ще з'єднуватися")]
    public async Task RunAsync_WhenHostIsStillConnecting()
    {
        const string reason = "З'єднання з Telegram ще встановлюється.";
        DomainException exception = new(ErrorCode.NotConnected, reason);
        _cli.Host.GetActiveClaimsAsync(CliFixture.Session, Arg.Any<CancellationToken>()).ThrowsAsync(exception);

        CommandResult result = await _cli.RunAsync("claims");

        Assert.Equal($"Помилка: {reason}", result.Diagnostic);
    }

    [Fact(DisplayName = "Невідомо, чи надіслано: код 1 і порада перевірити agentcomm claims")]
    public async Task RunAsync_WhenDeliveryIsUnknown()
    {
        DomainException exception = new(ErrorCode.DeliveryUnknown, "канал урвався");
        _cli.Host.GetActiveClaimsAsync(CliFixture.Session, Arg.Any<CancellationToken>()).ThrowsAsync(exception);

        CommandResult result = await _cli.RunAsync("claims");

        Assert.Equal(ExitCodes.Failure, result.ExitCode);
        Assert.Contains("agentcomm claims", result.Diagnostic);
    }

    [Fact(DisplayName = "Неочікуваний виняток: код 1 без тексту винятку, бо в ньому може бути зайве")]
    public async Task RunAsync_WhenExceptionIsUnexpected()
    {
        const string secret = "secret-detail";
        InvalidOperationException exception = new(secret);
        _cli.Host.GetActiveClaimsAsync(CliFixture.Session, Arg.Any<CancellationToken>()).ThrowsAsync(exception);

        CommandResult result = await _cli.RunAsync("claims");

        Assert.Equal(ExitCodes.Failure, result.ExitCode);
        Assert.DoesNotContain(secret, result.Diagnostic);
    }

    [Theory(DisplayName = "Помилка налаштувань під час створення клієнта: код 2 для команди, 0 для хука")]
    [InlineData(ExitCodes.UsageError, "claims")]
    [InlineData(ExitCodes.Success, "hook", "prompt")]
    public async Task RunAsync_WhenHostConfigurationIsBroken(int expectedExitCode, params string[] arguments)
    {
        DomainException exception = new(ErrorCode.InvalidInput, "Шлях має бути повним.");
        _cli.SetHostConfigurationError(exception);

        CommandResult result = await _cli.RunAsync(arguments);

        Assert.Equal(expectedExitCode, result.ExitCode);
        Assert.Contains(exception.Message, result.Diagnostic);
    }
}
