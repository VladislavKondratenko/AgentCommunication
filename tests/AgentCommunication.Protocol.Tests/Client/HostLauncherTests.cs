using AgentCommunication.Domain.Errors;
using AgentCommunication.Protocol.Channel;
using AgentCommunication.Protocol.Client;
using Xunit;

namespace AgentCommunication.Protocol.Tests.Client;

public sealed class HostLauncherTests
{
    [Fact(DisplayName = "Немає файлу Host — зрозуміла помилка замість очікування")]
    public void Launch_WhenFileIsMissing()
    {
        string missingPath = Path.Combine(Path.GetTempPath(), "agentcomm-missing", "host");
        ChannelOptions options = ChannelOptionsBuilder.Build(dataFolder: null, missingPath);
        HostLauncher launcher = new(options);

        DomainException exception = Assert.Throws<DomainException>(launcher.Launch);

        Assert.Equal(ErrorCode.HostUnavailable, exception.Code);
    }
}
