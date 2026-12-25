using AgentCommunication.Cli.Features.Shared.Commands;
using AgentCommunication.Cli.Tests.Mocks;
using AgentCommunication.Domain.Claims;
using AgentCommunication.Protocol.Agents;
using NSubstitute;
using Xunit;

namespace AgentCommunication.Cli.Tests.Features.Claims.Close;

public sealed class CloseCommandTests
{
    private readonly CliFixture _cli = new();

    [Theory(DisplayName = "Прапорець визначає вид закриття")]
    [InlineData("--done", ClaimClosingKind.Done)]
    [InlineData("--withdrawn", ClaimClosingKind.Withdrawn)]
    public async Task RunAsync_WhenKindIsGiven(string flag, ClaimClosingKind expectedKind)
    {
        CloseClaimRequest expected = new()
        {
            Session = CliFixture.Session,
            ClaimId = AgentSamples.ClaimId,
            Kind = expectedKind,
        };

        CommandResult result = await _cli.RunAsync("close", $"{AgentSamples.ClaimId}", flag);

        await _cli.Host.Received().CloseClaimAsync(expected, Arg.Any<CancellationToken>());
        Assert.Equal(ExitCodes.Success, result.ExitCode);
    }

    [Theory(DisplayName = "Без виду, з обома видами чи з поганим id — код 2, заявку не закрито")]
    [InlineData("close", "120")]
    [InlineData("close", "120", "--done", "--withdrawn")]
    [InlineData("close", "abc", "--done")]
    [InlineData("close", "--done")]
    public async Task RunAsync_WhenArgumentsAreInvalid(params string[] arguments)
    {
        CommandResult result = await _cli.RunAsync(arguments);

        await _cli.Host.DidNotReceive().CloseClaimAsync(Arg.Any<CloseClaimRequest>(), Arg.Any<CancellationToken>());
        Assert.Equal(ExitCodes.UsageError, result.ExitCode);
    }
}
