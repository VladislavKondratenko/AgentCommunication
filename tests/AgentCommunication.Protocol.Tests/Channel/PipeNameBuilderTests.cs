using System.Text;
using AgentCommunication.Protocol.Channel;
using Xunit;

namespace AgentCommunication.Protocol.Tests.Channel;

public sealed class PipeNameBuilderTests
{
    [Fact(DisplayName = "Сокет лежить у теці даних, а не в спільній /tmp")]
    public void BuildUnixPath_WhenFolderIsShort()
    {
        string path = PipeNameBuilder.BuildUnixPath("/Users/olena/.agentcomm");

        Assert.Equal("/Users/olena/.agentcomm/host.sock", path);
    }

    [Theory(DisplayName = "Задовгий шлях, зокрема в байтах кирилиці, замінює короткий у /tmp у межах macOS")]
    [InlineData('a', 200)]
    [InlineData('ї', 60)]
    public void BuildUnixPath_WhenFolderIsLong(char letter, int nameLength)
    {
        const int MacSocketPathBytes = 104;
        string longName = new(letter, nameLength);

        string path = PipeNameBuilder.BuildUnixPath($"/Users/{longName}");

        int pathBytes = Encoding.UTF8.GetByteCount(path);
        Assert.StartsWith("/tmp/agentcomm-", path, StringComparison.Ordinal);
        Assert.True(pathBytes < MacSocketPathBytes);
    }
}
