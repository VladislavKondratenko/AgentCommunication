using AgentCommunication.Protocol.Channel;
using AgentCommunication.Protocol.Updates;
using Xunit;

namespace AgentCommunication.Protocol.Tests.Updates;

public sealed class VersionNewsTests : IDisposable
{
    private const string NewVersion = "9.9.9";

    private readonly string _folder = Directory.CreateTempSubdirectory("agentcomm-test-").FullName;
    private readonly VersionNews _news;

    public VersionNewsTests()
    {
        ChannelOptions options = ChannelOptionsBuilder.Build(_folder, hostPath: null);
        _news = new(options);
    }

    private string FilePath => Path.Combine(_folder, VersionNews.FileName);

    [Theory(DisplayName = "Записане вікном видно іншим програмам; нового немає — новини немає")]
    [InlineData(NewVersion)]
    [InlineData(null)]
    public async Task FindNewVersion_WhenSaved(string? version)
    {
        await _news.SaveAsync("8.0.0", CancellationToken.None);
        await _news.SaveAsync(version, CancellationToken.None);

        string? found = _news.FindNewVersion();

        Assert.Equal(version, found);
    }

    [Theory(DisplayName = "Запис для іншої встановленої версії чи пошкоджений файл — новини немає")]
    [InlineData("""{"InstalledVersion":"0.0.1","NewVersion":"9.9.9"}""")]
    [InlineData("{")]
    [InlineData("null")]
    public async Task FindNewVersion_WhenFileIsUnusable(string content)
    {
        await File.WriteAllTextAsync(FilePath, content);

        string? found = _news.FindNewVersion();

        Assert.Null(found);
    }

    [Fact(DisplayName = "Вікно ще нічого не перевіряло — новини немає")]
    public void FindNewVersion_WhenFileIsMissing()
    {
        string? found = _news.FindNewVersion();

        Assert.Null(found);
    }

    public void Dispose()
    {
        Directory.Delete(_folder, recursive: true);
    }
}
