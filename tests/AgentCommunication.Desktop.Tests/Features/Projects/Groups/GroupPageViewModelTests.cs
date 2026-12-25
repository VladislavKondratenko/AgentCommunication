using AgentCommunication.Desktop.Features.Projects.Details;
using AgentCommunication.Desktop.Features.Projects.Groups;
using AgentCommunication.Desktop.Tests.Mocks;
using AgentCommunication.Domain.Connection;
using AgentCommunication.Domain.Errors;
using AgentCommunication.Protocol.Window;
using NSubstitute;
using Xunit;

namespace AgentCommunication.Desktop.Tests.Features.Projects.Groups;

public sealed class GroupPageViewModelTests : IDisposable
{
    private readonly DesktopFixture _desktop = new();

    [Fact(DisplayName = "Нову групу збережено: вікно повертається до проєкту")]
    public async Task Save_ReturnsToProject()
    {
        const long newGroupId = 2;
        ProjectChange expected = new() { RepositoryName = Samples.Bookstore, GroupId = newGroupId };
        GroupPageViewModel page = await OpenPageAsync();
        page.Picker.SelectedRow = page.Picker.Rows.Single(row => row.Group.Id == newGroupId);

        await page.SaveCommand.ExecuteAsync(CancellationToken.None);

        await _desktop.Host.Received(1).UpdateProjectAsync(expected, Arg.Any<CancellationToken>());
        Assert.IsType<ProjectPageViewModel>(_desktop.Workspace.Page);
    }

    [Fact(DisplayName = "Пошук ховає рядки, але вибрана група лишається вибраною")]
    public async Task Search_KeepsSelection()
    {
        const string query = "journal";
        GroupPageViewModel page = await OpenPageAsync();

        page.Picker.Query = query;
        page.Picker.SelectedRow = null;

        Assert.Single(page.Picker.Rows);
        Assert.Equal(Samples.BookstoreGroupId, page.Picker.SelectedSupergroup?.Id);
    }

    [Fact(DisplayName = "Групу, створену після відкриття екрана, видно після оновлення; вибір і пошук лишаються")]
    public async Task Refresh_ShowsNewGroupAndKeepsChoice()
    {
        const string query = "journal";
        const long selectedGroupId = 2;
        GroupSummary created = new() { Id = 6, Title = "Journal — нова", MemberCount = 1, IsSupergroup = true };
        GroupPageViewModel page = await OpenPageAsync();
        page.Picker.SelectedRow = page.Picker.Rows.Single(row => row.Group.Id == selectedGroupId);
        page.Picker.Query = query;
        _desktop.Host.GetGroupsAsync(Arg.Any<CancellationToken>()).Returns([.. Samples.Groups, created]);

        await page.Picker.RefreshCommand.ExecuteAsync(CancellationToken.None);

        Assert.Contains(page.Picker.Rows, row => row.Group == created);
        Assert.Equal(query, page.Picker.Query);
        Assert.Equal(selectedGroupId, page.Picker.SelectedSupergroup?.Id);
    }

    [Fact(DisplayName = "Оновлення не вдалося: старий список лишається, видно причину")]
    public async Task Refresh_WhenHostFails_KeepsList()
    {
        const string reason = "Немає зв'язку";
        DomainException exception = new(ErrorCode.HostUnavailable, reason);
        GroupPageViewModel page = await OpenPageAsync();
        IReadOnlyList<GroupRow> rows = page.Picker.Rows;
        _desktop.Host.GetGroupsAsync(Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromException<IReadOnlyList<GroupSummary>>(exception));

        await page.Picker.RefreshCommand.ExecuteAsync(CancellationToken.None);

        Assert.Same(rows, page.Picker.Rows);
        Assert.Equal(reason, page.Picker.ErrorText);
        Assert.Equal(Samples.BookstoreGroupId, page.Picker.SelectedSupergroup?.Id);
    }

    [Fact(DisplayName = "Вибраної групи більше немає: вибір переходить на схожу назву")]
    public async Task Refresh_WhenSelectedGroupIsGone_SelectsSuggested()
    {
        const long removedGroupId = 2;
        GroupPageViewModel page = await OpenPageAsync();
        page.Picker.SelectedRow = page.Picker.Rows.Single(row => row.Group.Id == removedGroupId);
        IReadOnlyList<GroupSummary> remaining = [.. Samples.Groups.Where(group => group.Id != removedGroupId)];
        _desktop.Host.GetGroupsAsync(Arg.Any<CancellationToken>()).Returns(remaining);

        await page.Picker.RefreshCommand.ExecuteAsync(CancellationToken.None);

        Assert.Equal(Samples.BookstoreGroupId, page.Picker.SelectedSupergroup?.Id);
    }

    public void Dispose() => _desktop.Dispose();

    private async ValueTask<GroupPageViewModel> OpenPageAsync()
    {
        await _desktop.OpenAsync(ConnectionState.Connected);
        _desktop.Navigator.OpenGroupChange(Samples.Bookstore);
        return _desktop.GetPage<GroupPageViewModel>();
    }
}
