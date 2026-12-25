using AgentCommunication.Cli.Features.Shared.Commands;
using AgentCommunication.Cli.Tests.Mocks;
using AgentCommunication.Domain.Errors;
using AgentCommunication.Protocol.Agents;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Xunit;

namespace AgentCommunication.Cli.Tests.Features.Shared.Sessions;

public sealed class SessionLinkProviderTests
{
    private const string Address = "/tmp/claude-messaging.sock";
    private const string Token = "secret-link-token";
    private const string Input = """{"session_id":"session-1","cwd":"/work/family-app"}""";

    private readonly CliFixture _cli = new();

    [Theory(DisplayName = "Обидві змінні Claude Code: кожен хук передає фоновому процесу канал чату")]
    [InlineData("session-start")]
    [InlineData("prompt")]
    [InlineData("post-edit")]
    public async Task FindLink_WhenHookRuns(string hookName)
    {
        AgentSession expected = BuildLinkedSession();
        _cli.SetLinkVariables(Address, Token);
        _cli.Host.GetOwnClaimsAsync(expected, Arg.Any<CancellationToken>()).Returns([]);

        await _cli.RunHookAsync(hookName, Input);

        await _cli.Host.Received().ReadNewMessagesAsync(expected, Arg.Any<CancellationToken>());
    }

    [Fact(DisplayName = "Обидві змінні Claude Code: команда передає фоновому процесу канал чату")]
    public async Task FindLink_WhenCommandRuns()
    {
        AgentSession expected = BuildLinkedSession();
        _cli.SetLinkVariables(Address, Token);

        await _cli.RunAsync("inbox");

        await _cli.Host.Received().ReadNewMessagesAsync(expected, Arg.Any<CancellationToken>());
    }

    [Theory(DisplayName = "Немає хоч однієї змінної або вона порожня: чат без каналу")]
    [InlineData(null, Token)]
    [InlineData("", Token)]
    [InlineData(Address, null)]
    [InlineData(Address, "")]
    public async Task FindLink_WhenVariableIsMissing(string? address, string? token)
    {
        _cli.SetLinkVariables(address, token);

        await _cli.RunAsync("inbox");

        await _cli.Host.Received().ReadNewMessagesAsync(CliFixture.Session, Arg.Any<CancellationToken>());
    }

    [Fact(DisplayName = "Відмова фонового процесу в команді: токена каналу немає ні у виводі, ні в помилці")]
    public async Task FindLink_WhenCommandFails()
    {
        AgentSession session = BuildLinkedSession();
        DomainException refusal = new(ErrorCode.NotConnected, "збій");
        _cli.SetLinkVariables(Address, Token);
        _cli.Host.ReadNewMessagesAsync(session, Arg.Any<CancellationToken>()).ThrowsAsync(refusal);

        CommandResult result = await _cli.RunAsync("inbox");

        string printed = $"{result.Output}{result.Diagnostic}{session}";
        Assert.DoesNotContain(Token, printed, StringComparison.Ordinal);
    }

    [Theory(DisplayName = "Відмова фонового процесу в хуку: токена каналу немає ні в контексті, ні в помилці")]
    [InlineData("session-start")]
    [InlineData("prompt")]
    [InlineData("post-edit")]
    public async Task FindLink_WhenHookFails(string hookName)
    {
        AgentSession session = BuildLinkedSession();
        DomainException refusal = new(ErrorCode.NotConnected, "збій");
        _cli.SetLinkVariables(Address, Token);
        _cli.Host.ReadNewMessagesAsync(session, Arg.Any<CancellationToken>()).ThrowsAsync(refusal);

        CommandResult result = await _cli.RunHookAsync(hookName, Input);

        string printed = $"{result.Output}{result.Diagnostic}";
        Assert.DoesNotContain(Token, printed, StringComparison.Ordinal);
    }

    private static AgentSession BuildLinkedSession()
    {
        SessionLink link = new() { Address = Address, Token = Token };
        return CliFixture.Session with { Link = link };
    }
}
