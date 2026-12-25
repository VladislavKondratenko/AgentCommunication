using AgentCommunication.Domain.Errors;
using AgentCommunication.Host.Features.Projects.Repositories;
using AgentCommunication.Host.Tests.Features.Projects.Mocks;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Projects.Repositories;

public sealed class GitExcludeWriterTests : IDisposable
{
    private const string IgnoredFile = "local.json";
    private const string ExpectedContent = "/local.json\n";

    private readonly TemporaryFolder _folder = new();
    private readonly GitExcludeWriter _writer;

    public GitExcludeWriterTests()
    {
        GitFolderVerifier verifier = new();
        _writer = new(verifier);
    }

    [Fact(DisplayName = "Тека info — посилання назовні: відмова, назовні нічого не з'являється")]
    public async Task EnsureExcluded_WhenInfoIsLinked()
    {
        string root = _folder.CreateFolder("repo");
        string gitFolder = _folder.CreateFolder("repo/.git");
        string outside = _folder.CreateFolder("outside");
        string link = Path.Combine(gitFolder, "info");
        await FolderLink.CreateAsync(link, outside);

        DomainException exception = await Assert.ThrowsAsync<DomainException>(() => EnsureExcludedAsync(root));

        string[] outsideFiles = Directory.GetFiles(outside);
        // Рекурсивне прибирання тимчасової теки не вміє видаляти junction.
        Directory.Delete(link);
        Assert.Equal(ErrorCode.InvalidInput, exception.Code);
        Assert.Empty(outsideFiles);
    }

    [Theory(DisplayName = "Файл .git веде в чужий репозиторій — відмова")]
    [InlineData("gitdir: ../other/.git")]
    [InlineData("gitdir: ../other/.git/worktrees/feature")]
    [InlineData("gitdir: ../other/.git/modules/library")]
    public async Task EnsureExcluded_WhenGitFolderIsForeign(string reference)
    {
        string root = _folder.CreateFolder("repo");
        _folder.WriteFile("repo/.git", reference);
        CreateMainRepository("other", worktreeFolder: "other-feature");

        DomainException exception = await Assert.ThrowsAsync<DomainException>(() => EnsureExcludedAsync(root));

        string[] written = Directory.GetFiles(_folder.Path, "exclude", SearchOption.AllDirectories);
        Assert.Equal(ErrorCode.InvalidInput, exception.Code);
        Assert.Empty(written);
    }

    [Theory(DisplayName = "Власний worktree і підмодуль записуються у свою службову теку")]
    [InlineData("feature", "gitdir: ../main/.git/worktrees/feature", "main/.git/info/exclude")]
    [InlineData("main/library", "gitdir: ../.git/modules/library", "main/.git/modules/library/info/exclude")]
    public async Task EnsureExcluded_WhenGitFolderIsOwn(string folderName, string reference, string expectedFile)
    {
        string root = _folder.CreateFolder(folderName);
        _folder.WriteFile($"{folderName}/.git", reference);
        CreateMainRepository("main", worktreeFolder: "feature");

        await EnsureExcludedAsync(root);

        string content = await File.ReadAllTextAsync(Path.Combine(_folder.Path, expectedFile));
        Assert.Equal(ExpectedContent, content);
    }

    public void Dispose()
    {
        _folder.Dispose();
    }

    // Розкладка й зворотні шляхи — як їх пише git: gitdir у worktree повний, core.worktree у підмодуля відносний.
    private void CreateMainRepository(string name, string worktreeFolder)
    {
        const string submoduleConfig = "[core]\n\tbare = false\n\tworktree = ../../../library\n";
        string worktreeEntry = Path.Combine(_folder.Path, worktreeFolder, ".git");
        _folder.WriteFile($"{name}/.git/worktrees/feature/gitdir", $"{worktreeEntry}\n");
        _folder.WriteFile($"{name}/.git/worktrees/feature/commondir", "../..\n");
        _folder.WriteFile($"{name}/.git/modules/library/config", submoduleConfig);
    }

    private async Task EnsureExcludedAsync(string root)
    {
        GitFolderLocator locator = new();
        GitFolders? folders = await locator.FindGitFoldersAsync(root, CancellationToken.None);
        Assert.NotNull(folders);
        await _writer.EnsureExcludedAsync(folders, IgnoredFile, CancellationToken.None);
    }
}
