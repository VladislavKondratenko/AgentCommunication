using AgentCommunication.Cli.Features.Shared.Commands;
using AgentCommunication.Cli.Tests.Mocks;
using AgentCommunication.Domain.Errors;
using AgentCommunication.Protocol.Agents;
using NSubstitute;
using Xunit;

namespace AgentCommunication.Cli.Tests.Features.Orchestration;

public sealed class OrchestratorCommandTests
{
    private readonly CliFixture _cli = new();

    [Theory(DisplayName = "Чат називає себе оркестратором; заміна іншого — лише з --replace (X44)")]
    [InlineData(false, "orchestrator")]
    [InlineData(true, "orchestrator", "--replace")]
    [InlineData(true, "orchestrator", "--replace", "--session", CliFixture.SessionId)]
    public async Task RunAsync_WhenChatIsOrchestrator(bool isReplacing, params string[] arguments)
    {
        OrchestratorRequest expected = new() { Session = CliFixture.Session, IsReplacing = isReplacing };

        CommandResult result = await _cli.RunAsync(arguments);

        await _cli.Host.Received(1).SetOrchestratorAsync(expected, Arg.Any<CancellationToken>());
        Assert.Equal(ExitCodes.Success, result.ExitCode);
        Assert.Equal("Цей чат тепер отримує задачі й повідомлення без адресата.", result.Output);
    }

    [Fact(DisplayName = "Оркестратор уже є: код 1, причина від фонового процесу, stdout порожній")]
    public async Task RunAsync_WhenOrchestratorIsTaken()
    {
        const string reason = "Оркестратор уже є.";
        DomainException exception = new(ErrorCode.OrchestratorTaken, reason);
        _cli.Host
            .SetOrchestratorAsync(Arg.Any<OrchestratorRequest>(), Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromException(exception));

        CommandResult result = await _cli.RunAsync("orchestrator");

        Assert.Equal(ExitCodes.Failure, result.ExitCode);
        Assert.Contains(reason, result.Diagnostic);
        Assert.Empty(result.Output);
    }

    [Fact(DisplayName = "Зайве значення: код 2, до фонового процесу запит не йде")]
    public async Task RunAsync_WhenArgumentIsExtra()
    {
        CommandResult result = await _cli.RunAsync("orchestrator", "extra");

        await _cli.Host
            .DidNotReceive()
            .SetOrchestratorAsync(Arg.Any<OrchestratorRequest>(), Arg.Any<CancellationToken>());
        Assert.Equal(ExitCodes.UsageError, result.ExitCode);
    }
}
