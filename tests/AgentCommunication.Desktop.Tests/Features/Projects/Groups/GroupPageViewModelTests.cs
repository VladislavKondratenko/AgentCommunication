using AgentCommunication.Desktop.Features.Projects.Details;
using AgentCommunication.Desktop.Features.Projects.Groups;
using AgentCommunication.Desktop.Tests.Mocks;
using AgentCommunication.Domain.Connection;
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

    public void Dispose() => _desktop.Dispose();

    private async ValueTask<GroupPageViewModel> OpenPageAsync()
    {
        await _desktop.OpenAsync(ConnectionState.Connected);
        _desktop.Navigator.OpenGroupChange(Samples.Bookstore);
        return _desktop.GetPage<GroupPageViewModel>();
    }
}
