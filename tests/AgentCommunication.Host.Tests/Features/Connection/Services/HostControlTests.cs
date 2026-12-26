using AgentCommunication.Host.Features.Connection.Services;
using AgentCommunication.Host.Features.Delivery.Handover;
using AgentCommunication.Host.Features.Delivery.Inbox;
using AgentCommunication.Host.Tests.Features.Delivery.Mocks;
using AgentCommunication.Protocol.Versions;
using Microsoft.Extensions.Hosting;
using NSubstitute;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Connection.Services;

public sealed class HostControlTests
{
    private readonly IHostApplicationLifetime _lifetime = Substitute.For<IHostApplicationLifetime>();
    private readonly IReachableChats _reachableChats = Substitute.For<IReachableChats>();
    private readonly IChatHandoverStore _handoverStore = Substitute.For<IChatHandoverStore>();
    private readonly HostControl _control;

    public HostControlTests()
    {
        _control = new(_lifetime, _reachableChats, _handoverStore);
    }

    [Fact(DisplayName = "Процес тієї самої версії працює далі")]
    public async Task StopOutdated_WhenVersionIsSame()
    {
        await _control.StopOutdatedAsync(ProgramVersion.Current, CancellationToken.None);

        Assert.NotEmpty(ProgramVersion.Current);
        Assert.DoesNotContain('+', ProgramVersion.Current);
        _lifetime.DidNotReceive().StopApplication();
        await _handoverStore.DidNotReceiveWithAnyArgs().SaveAsync([], CancellationToken.None);
    }

    [Fact(DisplayName = "Процес іншої версії зберігає чати й лише потім завершується")]
    public async Task StopOutdated_WhenVersionDiffers()
    {
        const string newVersion = "99.0.0";
        IReadOnlyList<ReachableChat> chats = [ReachableChatExample.Build("chat", DateTimeOffset.UnixEpoch)];
        _reachableChats.GetAll().Returns(chats);

        await _control.StopOutdatedAsync(newVersion, CancellationToken.None);

        Received.InOrder(() =>
        {
            _ = _handoverStore.SaveAsync(chats, CancellationToken.None);
            _lifetime.StopApplication();
        });
    }
}
