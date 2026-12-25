using AgentCommunication.Domain.Errors;
using AgentCommunication.Protocol.Channel;
using Xunit;

namespace AgentCommunication.Protocol.Tests.Channel;

public sealed class ChannelOptionsBuilderTests
{
    private static readonly string _root = Path.GetTempPath();

    [Fact(DisplayName = "Однакова тека даних дає однаковий канал, завершальний роздільник не важить")]
    public void Build_WhenFolderIsSame()
    {
        string folder = Path.Combine(_root, "agentcomm-first");
        string folderWithSeparator = $"{folder}{Path.DirectorySeparatorChar}";

        ChannelOptions first = ChannelOptionsBuilder.Build(folder, hostPath: null);
        ChannelOptions second = ChannelOptionsBuilder.Build(folderWithSeparator, hostPath: null);

        Assert.Equal(first.PipeName, second.PipeName);
    }

    [Fact(DisplayName = "Різні теки даних дають різні канали")]
    public void Build_WhenFoldersDiffer()
    {
        string firstFolder = Path.Combine(_root, "agentcomm-first");
        string secondFolder = Path.Combine(_root, "agentcomm-second");

        ChannelOptions first = ChannelOptionsBuilder.Build(firstFolder, hostPath: null);
        ChannelOptions second = ChannelOptionsBuilder.Build(secondFolder, hostPath: null);

        Assert.NotEqual(first.PipeName, second.PipeName);
    }

    [Fact(DisplayName = "Без налаштувань — тека .agentcomm у профілі та Host поруч із програмою")]
    public void Build_WhenNothingIsSet()
    {
        string profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        string expectedFolder = Path.Combine(profile, ".agentcomm");

        ChannelOptions options = ChannelOptionsBuilder.Build(dataFolder: null, hostPath: null);

        string hostName = Path.GetFileNameWithoutExtension(options.HostPath);
        Assert.Equal(expectedFolder, options.DataFolder);
        Assert.StartsWith(AppContext.BaseDirectory, options.HostPath);
        Assert.StartsWith("AgentCommunication", hostName);
    }

    [Theory(DisplayName = "Відносний шлях у налаштуваннях — помилка: клієнт і Host зрозуміли б його по-різному")]
    [InlineData("data", null)]
    [InlineData(null, "host")]
    public void Build_WhenPathIsRelative(string? dataFolder, string? hostPath)
    {
        DomainException exception = Assert.Throws<DomainException>(
            () => ChannelOptionsBuilder.Build(dataFolder, hostPath));

        Assert.Equal(ErrorCode.InvalidInput, exception.Code);
    }
}
