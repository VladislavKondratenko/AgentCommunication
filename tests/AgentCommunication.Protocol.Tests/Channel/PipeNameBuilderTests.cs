using System.Text;
using AgentCommunication.Protocol.Channel;
using Xunit;

namespace AgentCommunication.Protocol.Tests.Channel;

public sealed class PipeNameBuilderTests
{
    [Fact(DisplayName = "Сокет лежить у теці даних, а не в спільній /tmp")]
    public void BuildUnixPath_WhenFolderIsShort()
    {
        string path = PipeNameBuilder.BuildUnixPath("/Users/olena/.agentcomm", PipeRole.Host);

        Assert.Equal("/Users/olena/.agentcomm/host.sock", path);
    }

    [Theory(DisplayName = "Задовгий шлях, зокрема в байтах кирилиці, замінює короткий у /tmp у межах macOS")]
    [InlineData('a', 200)]
    [InlineData('ї', 60)]
    public void BuildUnixPath_WhenFolderIsLong(char letter, int nameLength)
    {
        const int MacSocketPathBytes = 104;
        string longName = new(letter, nameLength);

        string path = PipeNameBuilder.BuildUnixPath($"/Users/{longName}", PipeRole.Window);

        int pathBytes = Encoding.UTF8.GetByteCount(path);
        Assert.StartsWith("/tmp/agentcomm-", path, StringComparison.Ordinal);
        Assert.True(pathBytes < MacSocketPathBytes);
    }

    [Theory(DisplayName = "Вікно й фоновий процес тієї самої теки мають різні канали")]
    [InlineData("/Users/olena/.agentcomm")]
    [InlineData("/Users/olena/a-folder-name-long-enough-to-need-the-short-socket-path-in-tmp-instead-of-the-data-folder-itself")]
    public void Build_WhenRolesDiffer_GivesDifferentNames(string dataFolder)
    {
        string hostPath = PipeNameBuilder.BuildUnixPath(dataFolder, PipeRole.Host);
        string windowPath = PipeNameBuilder.BuildUnixPath(dataFolder, PipeRole.Window);
        string hostName = PipeNameBuilder.BuildWindowsName(dataFolder, PipeRole.Host);
        string windowName = PipeNameBuilder.BuildWindowsName(dataFolder, PipeRole.Window);

        Assert.NotEqual(hostPath, windowPath);
        Assert.NotEqual(hostName, windowName);
    }
}
