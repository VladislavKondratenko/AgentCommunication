using AgentCommunication.Domain.Errors;
using AgentCommunication.Host.Features.Projects.Storage;
using AgentCommunication.Host.Tests.Features.Projects.Mocks;
using Microsoft.Extensions.Options;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Projects.Storage;

public sealed class ProjectStoreTests : IDisposable
{
    private const string FileName = "projects.json";

    private readonly TemporaryFolder _folder = new();

    [Fact(DisplayName = "Збережене читається новим екземпляром без втрат, зайвих файлів не лишається")]
    public async Task Update_WhenReopened()
    {
        ProjectSettings project = BuildProject();
        using ProjectStore store = CreateStore();
        using ProjectStore reopened = CreateStore();

        await store.UpdateAsync(_ => [project], CancellationToken.None);
        IReadOnlyList<ProjectSettings> projects = reopened.GetProjects();

        string[] files = Directory.GetFiles(_folder.Path);
        string file = Assert.Single(files);
        ProjectSettings loaded = Assert.Single(projects);
        Assert.Equal(project, loaded);
        Assert.Equal(FileName, Path.GetFileName(file));
    }

    [Fact(DisplayName = "Відхилена зміна нічого не міняє, і сховище працює далі")]
    public async Task Update_WhenChangeThrows()
    {
        ProjectSettings project = BuildProject();
        using ProjectStore store = CreateStore();
        await store.UpdateAsync(_ => [project], CancellationToken.None);

        await Assert.ThrowsAsync<InvalidOperationException>(
            async () => await store.UpdateAsync(_ => throw new InvalidOperationException(), CancellationToken.None));
        await store.UpdateAsync(projects => projects, CancellationToken.None);

        IReadOnlyList<ProjectSettings> current = store.GetProjects();
        ProjectSettings kept = Assert.Single(current);
        Assert.Equal(project, kept);
    }

    [Theory(DisplayName = "Пошкоджений файл — помилка, а не порожній список, і його вміст не затирається")]
    [InlineData("{ broken")]
    [InlineData("null")]
    [InlineData("""{"Projects":null}""")]
    public async Task Update_WhenFileIsBroken(string content)
    {
        string path = _folder.WriteFile(FileName, content);
        using ProjectStore store = CreateStore();

        DomainException exception = await Assert.ThrowsAsync<DomainException>(
            async () => await store.UpdateAsync(_ => [], CancellationToken.None));

        string contentAfter = await File.ReadAllTextAsync(path);
        Assert.Equal(ErrorCode.Internal, exception.Code);
        Assert.Equal(content, contentAfter);
    }

    public void Dispose()
    {
        _folder.Dispose();
    }

    private ProjectStore CreateStore()
    {
        ProjectStoreOptions options = new() { DataFolder = _folder.Path };
        IOptions<ProjectStoreOptions> wrappedOptions = Options.Create(options);
        return new(wrappedOptions);
    }

    private static ProjectSettings BuildProject()
    {
        DateOnly date = new(2026, 12, 25);
        return new()
        {
            RepositoryName = "acme/budget",
            Folder = "D:/budget",
            GroupId = ProjectsSandbox.GroupId,
            GroupTitle = "Bookstore — агенти",
            DailyLimit = 50,
            IsPaused = true,
            Usage = new() { Date = date, SentCount = 7, ExtraCount = 10 },
        };
    }
}
