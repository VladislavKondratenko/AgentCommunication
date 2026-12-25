using AgentCommunication.Cli.Features.Shared.Commands;
using AgentCommunication.Cli.Tests.Mocks;
using AgentCommunication.Protocol.Agents;
using NSubstitute;
using Xunit;

namespace AgentCommunication.Cli.Tests.Features.Shared.Sessions;

public sealed class AgentSessionProviderTests
{
    private readonly CliFixture _cli = new();

    [Fact(DisplayName = "Чат береться зі змінної Claude Code, тека — поточна")]
    public async Task GetSession_WhenVariableIsSet()
    {
        _cli.SetNewMessages();

        await _cli.RunAsync("inbox");

        await _cli.Host.Received().ReadNewMessagesAsync(CliFixture.Session, Arg.Any<CancellationToken>());
    }

    [Fact(DisplayName = "Явний --session важливіший за змінну")]
    public async Task GetSession_WhenOptionIsGiven()
    {
        const string explicitId = "session-2";
        AgentSession expected = new() { SessionId = explicitId, Folder = CliFixture.Folder };

        await _cli.RunAsync("inbox", "--session", explicitId);

        await _cli.Host.Received().ReadNewMessagesAsync(expected, Arg.Any<CancellationToken>());
    }

    [Fact(DisplayName = "Без параметра й змінної — код 2 і підказка про --session")]
    public async Task GetSession_WhenSessionIsUnknown()
    {
        _cli.RemoveSessionVariable();

        CommandResult result = await _cli.RunAsync("inbox");

        Assert.Equal(ExitCodes.UsageError, result.ExitCode);
        Assert.Contains("--session", result.Diagnostic);
    }
}
