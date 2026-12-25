using AgentCommunication.Cli.Features.Shared.Commands;
using AgentCommunication.Cli.Tests.Mocks;
using Xunit;

namespace AgentCommunication.Cli.Tests.Features.Messages.Inbox;

public sealed class InboxCommandTests
{
    private readonly CliFixture _cli = new();

    [Fact(DisplayName = "Непрочитаного немає — про це сказано, код 0")]
    public async Task RunAsync_WhenNoMessages()
    {
        _cli.SetNewMessages();

        CommandResult result = await _cli.RunAsync("inbox");

        Assert.Equal(ExitCodes.Success, result.ExitCode);
        Assert.Equal("Нових повідомлень немає.", result.Output);
    }
}
