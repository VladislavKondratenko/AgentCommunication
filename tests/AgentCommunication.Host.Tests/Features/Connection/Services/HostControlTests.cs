using AgentCommunication.Host.Features.Connection.Services;
using AgentCommunication.Protocol.Versions;
using Microsoft.Extensions.Hosting;
using NSubstitute;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Connection.Services;

public sealed class HostControlTests
{
    private readonly IHostApplicationLifetime _lifetime = Substitute.For<IHostApplicationLifetime>();

    [Fact(DisplayName = "Процес тієї самої версії працює далі")]
    public async Task StopOutdated_WhenVersionIsSame()
    {
        HostControl control = new(_lifetime);

        await control.StopOutdatedAsync(ProgramVersion.Current, CancellationToken.None);

        Assert.NotEmpty(ProgramVersion.Current);
        Assert.DoesNotContain('+', ProgramVersion.Current);
        _lifetime.DidNotReceive().StopApplication();
    }

    [Fact(DisplayName = "Процес іншої версії завершується")]
    public async Task StopOutdated_WhenVersionDiffers()
    {
        HostControl control = new(_lifetime);

        await control.StopOutdatedAsync("99.0.0", CancellationToken.None);

        _lifetime.Received(1).StopApplication();
    }
}
