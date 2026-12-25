using AgentCommunication.Cli.Features.Shared.Commands;
using AgentCommunication.Cli.Tests.Mocks;
using AgentCommunication.Domain.Errors;
using AgentCommunication.Protocol.Agents;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Xunit;

namespace AgentCommunication.Cli.Tests.Features.Hooks;

public sealed class HookCommandTests
{
    private const string SessionStart = "session-start";
    private const string Prompt = "prompt";
    private const string PostEdit = "post-edit";
    private const string Input = """{"session_id":"session-1","cwd":"/work/family-app"}""";

    private readonly CliFixture _cli = new();

    [Theory(DisplayName = "Невідомий хук чи зайві аргументи: код 0, бо 2 для Claude Code — заборона (A8)")]
    [InlineData("hook")]
    [InlineData("hook", "unknown")]
    [InlineData("hook", "prompt", "extra")]
    public async Task RunAsync_WhenArgumentsAreInvalid(params string[] arguments)
    {
        CommandResult result = await _cli.RunAsync(arguments);

        Assert.Equal(ExitCodes.Success, result.ExitCode);
        Assert.Empty(result.Output);
        Assert.NotEmpty(result.Diagnostic);
    }

    [Theory(DisplayName = "Непридатний ввід: код 0 і порожній stdout")]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("not json")]
    [InlineData("""{"cwd":"/work"}""")]
    [InlineData("""{"session_id":"a; rm","cwd":"/work"}""")]
    public async Task RunAsync_WhenInputIsInvalid(string json)
    {
        CommandResult result = await _cli.RunHookAsync(Prompt, json);

        Assert.Equal(ExitCodes.Success, result.ExitCode);
        Assert.Empty(result.Output);
        Assert.NotEmpty(result.Diagnostic);
    }

    [Theory(DisplayName = "Непідключений репозиторій або збій: хук мовчить, код 0")]
    [InlineData(SessionStart, ErrorCode.ProjectNotFound)]
    [InlineData(SessionStart, ErrorCode.HostUnavailable)]
    [InlineData(Prompt, ErrorCode.ProjectNotFound)]
    [InlineData(Prompt, ErrorCode.HostUnavailable)]
    [InlineData(PostEdit, ErrorCode.ProjectNotFound)]
    [InlineData(PostEdit, ErrorCode.InvalidInput)]
    public async Task RunAsync_WhenHostFails(string hookName, ErrorCode code)
    {
        DomainException exception = new(code, "збій");
        _cli.Host.ReadNewMessagesAsync(CliFixture.Session, Arg.Any<CancellationToken>()).ThrowsAsync(exception);

        CommandResult result = await _cli.RunHookAsync(hookName, Input);

        Assert.Equal(ExitCodes.Success, result.ExitCode);
        Assert.Empty(result.Output);
    }

    [Fact(DisplayName = "Вичерпаний час: хук скасовує запит до фонового процесу й завершується з кодом 0")]
    public async Task RunAsync_WhenTimeIsOver()
    {
        _cli.SetExpiredTimeLimits();
        _cli.Host
            .ReadNewMessagesAsync(CliFixture.Session, Arg.Any<CancellationToken>())
            .Returns<IReadOnlyList<InboxMessage>>(call =>
            {
                call.Arg<CancellationToken>().ThrowIfCancellationRequested();
                return [];
            });

        CommandResult result = await _cli.RunHookAsync(Prompt, Input);

        Assert.Equal(ExitCodes.Success, result.ExitCode);
        Assert.Empty(result.Output);
        Assert.Contains("вичерпано час", result.Diagnostic);
    }
}
