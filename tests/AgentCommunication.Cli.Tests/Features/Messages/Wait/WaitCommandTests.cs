using AgentCommunication.Cli.Features.Shared.Commands;
using AgentCommunication.Cli.Tests.Mocks;
using AgentCommunication.Domain.Errors;
using AgentCommunication.Protocol.Agents;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Xunit;

namespace AgentCommunication.Cli.Tests.Features.Messages.Wait;

public sealed class WaitCommandTests
{
    private readonly CliFixture _cli = new();

    [Fact(DisplayName = "Повідомлення друкується разом із командою, щоб чекати далі, код 0")]
    public async Task RunAsync_WhenMessageArrives()
    {
        InboxMessage reply = AgentSamples.BuildReply();
        _cli.Host.WaitMessagesAsync(CliFixture.Session, Arg.Any<CancellationToken>()).Returns([reply]);

        CommandResult result = await _cli.RunAsync("wait");

        Assert.Equal(ExitCodes.Success, result.ExitCode);
        Assert.Contains(AgentSamples.ReplyText, result.Output);
        Assert.EndsWith($"{CliFixture.ProgramCall} wait --session {CliFixture.SessionId}", result.Output);
    }

    [Theory(DisplayName = "Зв'язок зник до чи під час очікування — код 4")]
    [InlineData(ErrorCode.HostUnavailable)]
    [InlineData(ErrorCode.DeliveryUnknown)]
    public async Task RunAsync_WhenHostIsLost(ErrorCode code)
    {
        DomainException exception = new(code, "зв'язок урвався");
        _cli.Host.WaitMessagesAsync(CliFixture.Session, Arg.Any<CancellationToken>()).ThrowsAsync(exception);

        CommandResult result = await _cli.RunAsync("wait");

        Assert.Equal(ExitCodes.Unavailable, result.ExitCode);
        Assert.Empty(result.Output);
    }
}
