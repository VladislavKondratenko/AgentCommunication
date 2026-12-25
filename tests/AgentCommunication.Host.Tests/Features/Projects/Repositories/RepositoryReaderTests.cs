using System.Globalization;
using AgentCommunication.Domain.Errors;
using AgentCommunication.Domain.Projects;
using AgentCommunication.Host.Features.Projects.Repositories;
using AgentCommunication.Host.Tests.Features.Projects.Mocks;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Projects.Repositories;

public sealed class RepositoryReaderTests : IDisposable
{
    private const string Name = "acme/budget";
    private const string Config = "[remote \"origin\"]\n\turl = git@github.com:acme/budget.git\n";

    private readonly TemporaryFolder _folder = new();
    private readonly RepositoryReader _reader;

    public RepositoryReaderTests()
    {
        OriginParser parser = new();
        GitFolderLocator locator = new();
        _reader = new(parser, locator);
    }

    [Fact(DisplayName = "Підтека клону, навіть ще не створена, належить репозиторію")]
    public async Task FindRepository_WhenFolderIsNested()
    {
        string clone = CreateClone();
        string nested = Path.Combine(clone, "src", "missing");

        RepositoryInfo? repository = await _reader.FindRepositoryAsync(nested, CancellationToken.None);

        Assert.Equal(Name, repository?.Name);
        Assert.Equal(clone, repository?.Folder);
    }

    [Theory(DisplayName = "Worktree отримує назву з конфігурації основного клону")]
    [InlineData(true)]
    [InlineData(false)]
    public async Task FindRepository_WhenFolderIsWorktree(bool isAbsolute)
    {
        string clone = CreateClone();
        _folder.WriteFile("clone/.git/worktrees/feature/commondir", "../..\n");
        string cloneReference = isAbsolute ? clone : "../clone";
        _folder.WriteFile("feature/.git", $"gitdir: {cloneReference}/.git/worktrees/feature\n");
        string nested = _folder.CreateFolder("feature/src");
        string expectedFolder = Path.Combine(_folder.Path, "feature");

        RepositoryInfo? repository = await _reader.FindRepositoryAsync(nested, CancellationToken.None);

        Assert.Equal(Name, repository?.Name);
        Assert.Equal(expectedFolder, repository?.Folder);
    }

    [Fact(DisplayName = "Пошкоджений .git-файл не дає репозиторію")]
    public async Task FindRepository_WhenGitFileIsBroken()
    {
        _folder.WriteFile("broken/.git", "not a reference");
        string folder = Path.Combine(_folder.Path, "broken");

        RepositoryInfo? repository = await _reader.FindRepositoryAsync(folder, CancellationToken.None);

        Assert.Null(repository);
    }

    [Theory(DisplayName = "Відносний шлях не шукається від теки фонового процесу")]
    [InlineData("")]
    [InlineData("src")]
    public async Task FindRepository_WhenPathIsRelative(string folder)
    {
        RepositoryInfo? repository = await _reader.FindRepositoryAsync(folder, CancellationToken.None);

        Assert.Null(repository);
    }

    [Fact(DisplayName = "Для вікна відсутній origin — помилка введення")]
    public async Task GetRepository_WhenOriginIsMissing()
    {
        _folder.WriteFile("local/.git/config", "[core]\n\tbare = false\n");
        string folder = Path.Combine(_folder.Path, "local");

        DomainException exception = await Assert.ThrowsAsync<DomainException>(
            async () => await _reader.GetRepositoryAsync(folder, CancellationToken.None));

        Assert.Equal(ErrorCode.InvalidInput, exception.Code);
    }

    [Theory(DisplayName = "Origin не на GitHub — відмова, що називає GitHub, обома мовами")]
    [InlineData("en")]
    [InlineData("uk")]
    public async Task GetRepository_WhenOriginIsNotGitHub(string language)
    {
        string folder = _folder.CreateFolder("foreign");
        _folder.WriteFile("foreign/.git/config", "[remote \"origin\"]\n\turl = https://gitlab.com/acme/budget.git\n");
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(language);

        DomainException exception = await Assert.ThrowsAsync<DomainException>(
            async () => await _reader.GetRepositoryAsync(folder, CancellationToken.None));

        Assert.Equal(ErrorCode.InvalidInput, exception.Code);
        Assert.Contains("GitHub", exception.Message, StringComparison.Ordinal);
    }

    public void Dispose()
    {
        _folder.Dispose();
    }

    private string CreateClone()
    {
        _folder.WriteFile("clone/.git/config", Config);
        return Path.Combine(_folder.Path, "clone");
    }
}
