using AgentCommunication.Domain.Errors;
using AgentCommunication.Protocol.Channel;
using AgentCommunication.Protocol.Client;
using AgentCommunication.Protocol.Resources;
using AgentCommunication.Protocol.Updates;
using NSubstitute;
using Xunit;

namespace AgentCommunication.Protocol.Tests.Client;

public sealed class HostLauncherTests
{
    private readonly IUpdateMark _updateMark = Substitute.For<IUpdateMark>();

    [Fact(DisplayName = "Йде оновлення — Host не запускається, бо не дав би замінити файли")]
    public void Launch_WhenUpdating()
    {
        ChannelOptions options = ChannelOptionsBuilder.Build(dataFolder: null, hostPath: null);
        HostLauncher launcher = new(options, _updateMark);
        _updateMark.IsActive.Returns(true);

        DomainException exception = Assert.Throws<DomainException>(launcher.Launch);

        Assert.Equal(ErrorCode.HostUnavailable, exception.Code);
        Assert.Equal(Texts.HostUpdating, exception.Message);
    }

    [Fact(DisplayName = "Немає файлу Host — зрозуміла помилка замість очікування")]
    public void Launch_WhenFileIsMissing()
    {
        string missingPath = Path.Combine(Path.GetTempPath(), "agentcomm-missing", "host");
        ChannelOptions options = ChannelOptionsBuilder.Build(dataFolder: null, missingPath);
        HostLauncher launcher = new(options, _updateMark);

        DomainException exception = Assert.Throws<DomainException>(launcher.Launch);

        Assert.Equal(ErrorCode.HostUnavailable, exception.Code);
    }
}
