using AgentCommunication.Protocol.Channel;
using AgentCommunication.Protocol.Server;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace AgentCommunication.Protocol.Tests.Server;

public sealed class HostLockTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("agentcomm-test-").FullName;

    [Fact(DisplayName = "Другий Host замка не отримує, доки перший його не звільнив")]
    public void TryAcquire_WhenHeld()
    {
        HostLock first = CreateLock();
        HostLock second = CreateLock();

        using IDisposable? held = first.TryAcquire();
        using IDisposable? refused = second.TryAcquire();
        held?.Dispose();
        using IDisposable? acquired = second.TryAcquire();

        Assert.NotNull(held);
        Assert.Null(refused);
        Assert.NotNull(acquired);
    }

    public void Dispose()
    {
        Directory.Delete(_folder, recursive: true);
    }

    private HostLock CreateLock()
    {
        ChannelOptions options = ChannelOptionsBuilder.Build(_folder, hostPath: null);
        return new(options, NullLogger<HostLock>.Instance);
    }
}
