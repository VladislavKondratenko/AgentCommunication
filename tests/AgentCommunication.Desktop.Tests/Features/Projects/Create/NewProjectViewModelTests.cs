using AgentCommunication.Desktop.Features.Projects.Create;
using AgentCommunication.Desktop.Features.Projects.Details;
using AgentCommunication.Desktop.Tests.Mocks;
using AgentCommunication.Domain.Connection;
using AgentCommunication.Domain.Errors;
using AgentCommunication.Domain.Projects;
using AgentCommunication.Protocol.Window;
using NSubstitute;
using Xunit;

namespace AgentCommunication.Desktop.Tests.Features.Projects.Create;

public sealed class NewProjectViewModelTests : IDisposable
{
    private readonly DesktopFixture _desktop = new();

    [Fact(DisplayName = "Тека обрана: схожа група вже вибрана, хуки ввімкнено, проєкт додається")]
    public async Task Add_SendsProjectWithHooks()
    {
        NewProject expected = new()
        {
            Folder = Samples.Repository.Folder,
            GroupId = Samples.BookstoreGroupId,
            AreHooksInstalled = true,
        };
        NewProjectViewModel page = await PickFolderAsync();

        await page.AddCommand.ExecuteAsync(CancellationToken.None);

        await _desktop.Host.Received(1).AddProjectAsync(expected, Arg.Any<CancellationToken>());
        ProjectPageViewModel opened = _desktop.GetPage<ProjectPageViewModel>();
        Assert.Equal(Samples.Bookstore, opened.RepositoryName);
    }

    [Fact(DisplayName = "Звичайну групу додати не можна, і вікно пояснює чому")]
    public async Task Select_WhenBasicGroup_BlocksAdding()
    {
        NewProjectViewModel page = await PickFolderAsync();

        page.Picker.SelectedRow = page.Picker.Rows.Single(row => row.Group.Id == Samples.BasicGroupId);

        Assert.False(page.AddCommand.CanExecute(null));
        Assert.True(page.Picker.IsUpgradeNoteVisible);
    }

    [Fact(DisplayName = "Обрана тека не репозиторій: причина на екрані, список груп не відкривається")]
    public async Task PickFolder_WhenNotRepository_ShowsReason()
    {
        const string reason = "У цій теці немає репозиторію.";
        DomainException refusal = new(ErrorCode.InvalidInput, reason);
        _desktop.Host.GetRepositoryAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromException<RepositoryInfo>(refusal));

        NewProjectViewModel page = await PickFolderAsync();

        Assert.Equal(reason, page.ErrorText);
        Assert.False(page.HasRepository);
    }

    [Fact(DisplayName = "Проєкт не додався: сторінка лишається з причиною")]
    public async Task Add_WhenRefused_ShowsReason()
    {
        const string reason = "Не вдалося підключити агентів.";
        DomainException refusal = new(ErrorCode.InvalidInput, reason);
        _desktop.Host.AddProjectAsync(Arg.Any<NewProject>(), Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromException(refusal));
        NewProjectViewModel page = await PickFolderAsync();

        await page.AddCommand.ExecuteAsync(CancellationToken.None);

        Assert.Equal(reason, page.ErrorText);
        Assert.Same(page, _desktop.Workspace.Page);
    }

    public void Dispose() => _desktop.Dispose();

    private async ValueTask<NewProjectViewModel> PickFolderAsync()
    {
        await _desktop.OpenAsync(ConnectionState.Connected);
        _desktop.Navigator.OpenNewProject();
        NewProjectViewModel page = _desktop.GetPage<NewProjectViewModel>();
        await page.PickFolderCommand.ExecuteAsync(CancellationToken.None);
        return page;
    }
}
