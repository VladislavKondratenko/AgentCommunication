using AgentCommunication.Cli.Features.Shared.Commands;
using AgentCommunication.Cli.Tests.Mocks;
using AgentCommunication.Domain.Claims;
using NSubstitute;
using Xunit;

namespace AgentCommunication.Cli.Tests.Features.Claims.List;

public sealed class ClaimsCommandTests
{
    private readonly CliFixture _cli = new();

    [Fact(DisplayName = "Заявки йдуть за id: порядок у списку — це черговість (X8)")]
    public async Task RunAsync_WhenClaimsExist()
    {
        const long laterId = 130;
        Claim earlier = AgentSamples.BuildClaim(AgentSamples.ClaimId);
        Claim later = AgentSamples.BuildClaim(laterId) with { IsStale = true };
        _cli.Host.GetActiveClaimsAsync(CliFixture.Session, Arg.Any<CancellationToken>()).Returns([later, earlier]);

        CommandResult result = await _cli.RunAsync("claims");

        int earlierIndex = result.Output.IndexOf($"Заявка {AgentSamples.ClaimId}", StringComparison.Ordinal);
        int laterIndex = result.Output.IndexOf($"Заявка {laterId}", StringComparison.Ordinal);
        Assert.InRange(earlierIndex, 0, laterIndex);
        Assert.Contains("застаріла", result.Output);
    }

    [Fact(DisplayName = "Заявок немає — про це сказано, код 0")]
    public async Task RunAsync_WhenNoClaims()
    {
        _cli.Host.GetActiveClaimsAsync(CliFixture.Session, Arg.Any<CancellationToken>()).Returns([]);

        CommandResult result = await _cli.RunAsync("claims");

        Assert.Equal(ExitCodes.Success, result.ExitCode);
        Assert.Equal("Чинних заявок немає.", result.Output);
    }
}
