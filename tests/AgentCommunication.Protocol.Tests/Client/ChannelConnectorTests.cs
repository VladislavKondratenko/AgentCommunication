using System.IO.Pipes;
using System.Runtime.Versioning;
using System.Security.AccessControl;
using System.Security.Principal;
using AgentCommunication.Domain.Errors;
using AgentCommunication.Protocol.Resources;
using AgentCommunication.Protocol.Tests.Mocks;
using NSubstitute;
using Xunit;

namespace AgentCommunication.Protocol.Tests.Client;

public sealed class ChannelConnectorTests
{
    private const int DefaultBufferSize = 0;

    [WindowsFact(DisplayName = "До Host немає доступу — пояснення про адміністратора, другий Host не піднімається")]
    [SupportedOSPlatform("windows")]
    public async Task ResetLoginAsync_WhenAccessIsDenied()
    {
        await using TestChannel channel = new();
        string expected = Texts.ChannelAccessDenied;
        await using NamedPipeServerStream closedHost = CreateClosedHost(channel.Options.PipeName);

        DomainException exception = await Assert.ThrowsAsync<DomainException>(
            async () => await channel.WindowClient.ResetLoginAsync(channel.Token));

        Assert.Equal(ErrorCode.HostUnavailable, exception.Code);
        Assert.Equal(expected, exception.Message);
        channel.Launcher.DidNotReceive().Launch();
    }

    [SupportedOSPlatform("windows")]
    private static NamedPipeServerStream CreateClosedHost(string pipeName)
    {
        SecurityIdentifier everyone = new(WellKnownSidType.WorldSid, domainSid: null);
        PipeAccessRule denial = new(everyone, PipeAccessRights.ReadWrite, AccessControlType.Deny);
        PipeSecurity security = new();
        security.AddAccessRule(denial);

        return NamedPipeServerStreamAcl.Create(
            pipeName,
            PipeDirection.InOut,
            NamedPipeServerStream.MaxAllowedServerInstances,
            PipeTransmissionMode.Byte,
            PipeOptions.Asynchronous,
            DefaultBufferSize,
            DefaultBufferSize,
            security);
    }
}
