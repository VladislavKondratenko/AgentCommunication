using System.Linq.Expressions;
using AgentCommunication.Desktop.Features.Projects.Groups;
using AgentCommunication.Desktop.Features.Shared.Dialogs;
using AgentCommunication.Desktop.Tests.Mocks;
using AgentCommunication.Domain.Connection;
using AgentCommunication.Domain.Errors;
using NSubstitute;
using Xunit;

namespace AgentCommunication.Desktop.Tests.Features.Projects.Groups;

public sealed class GroupConversionTests : IDisposable
{
    private const string BasicGroupTitle = "Bookstore обговорення";

    private static readonly GroupSummary Supergroup =
        new() { Id = 7, Title = BasicGroupTitle, MemberCount = 5, IsSupergroup = true };

    private readonly DesktopFixture _desktop = new();

    [Fact(DisplayName = "Людина відмовилася: Telegram ні про що не просять, вибір лишається")]
    public async Task Convert_WhenDeclined()
    {
        GroupPickerViewModel picker = await OpenPickerAsync();
        SetConfirmed(false);

        await picker.Conversion.ConvertCommand.ExecuteAsync(CancellationToken.None);

        await _desktop.Host.DidNotReceiveWithAnyArgs().ConvertGroupAsync(default, default);
        Assert.Equal(Samples.BasicGroupId, picker.SelectedRow?.Group.Id);
        Assert.True(picker.Conversion.IsOffered);
        Assert.False(picker.Conversion.IsRunning);
    }

    [Fact(DisplayName = "Групу перетворено: список оновлено, супергрупу вибрано, пошук лишився, підтвердження називає групу")]
    public async Task Convert_WhenConfirmed()
    {
        const string query = "обговорення";
        Expression<Predicate<ConfirmationRequest>> isAboutGroup =
            request => request.Title.Contains(BasicGroupTitle, StringComparison.Ordinal);
        GroupPickerViewModel picker = await OpenPickerAsync();
        picker.Query = query;
        SetConfirmed(true);
        SetConverted();
        IEnumerable<GroupSummary> others = Samples.Groups.Where(group => group.Id != Samples.BasicGroupId);
        SetGroups([.. others, Supergroup]);

        await picker.Conversion.ConvertCommand.ExecuteAsync(CancellationToken.None);

        GroupRow shown = Assert.Single(picker.Rows);
        Assert.Equal(Supergroup, shown.Group);
        Assert.Equal(Supergroup, picker.SelectedSupergroup);
        Assert.Same(shown, picker.SelectedRow);
        Assert.Equal(query, picker.Query);
        Assert.False(picker.Conversion.IsOffered);
        await _desktop.ConfirmationDialog.Received(1).ConfirmAsync(
            Arg.Is(isAboutGroup), Arg.Any<CancellationToken>());
    }

    [Theory(DisplayName = "Список іще не знає про супергрупу або не завантажився: її все одно видно й вибрано, старої немає")]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Convert_WhenListIsStale(bool isLoaded)
    {
        GroupPickerViewModel picker = await OpenPickerAsync();
        SetConfirmed(true);
        SetConverted();
        if (isLoaded is false)
        {
            DomainException failure = new(ErrorCode.NotConnected, "Немає зв'язку");
            _desktop.Host.GetGroupsAsync(Arg.Any<CancellationToken>())
                .Returns(ValueTask.FromException<IReadOnlyList<GroupSummary>>(failure));
        }

        await picker.Conversion.ConvertCommand.ExecuteAsync(CancellationToken.None);

        Assert.Equal(Supergroup, picker.SelectedSupergroup);
        Assert.DoesNotContain(picker.Rows, row => row.Group.Id == Samples.BasicGroupId);
        Assert.Equal(Samples.Groups.Count, picker.Rows.Count);
    }

    [Fact(DisplayName = "Telegram відмовив: видно причину, список і вибір ті самі; інший вибір її прибирає")]
    public async Task Convert_WhenHostFails()
    {
        const string reason = "Немає прав";
        DomainException failure = new(ErrorCode.TelegramFailed, reason);
        GroupPickerViewModel picker = await OpenPickerAsync();
        IReadOnlyList<GroupRow> rows = picker.Rows;
        SetConfirmed(true);
        _desktop.Host.ConvertGroupAsync(Arg.Any<long>(), Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromException<GroupSummary>(failure));

        await picker.Conversion.ConvertCommand.ExecuteAsync(CancellationToken.None);
        string? shownReason = picker.Conversion.ErrorText;
        long? selectedId = picker.SelectedRow?.Group.Id;
        picker.SelectedRow = picker.Rows.Single(row => row.Group.Id == Samples.BookstoreGroupId);

        Assert.Equal(reason, shownReason);
        Assert.Equal(Samples.BasicGroupId, selectedId);
        Assert.Same(rows, picker.Rows);
        Assert.Null(picker.Conversion.ErrorText);
    }

    [Fact(DisplayName = "Поки група перетворюється, повторне натискання й оновлення списку не діють")]
    public async Task Convert_WhenAlreadyRunning()
    {
        TaskCompletionSource<GroupSummary> answer = new();
        GroupPickerViewModel picker = await OpenPickerAsync();
        SetConfirmed(true);
        _desktop.Host.ConvertGroupAsync(Samples.BasicGroupId, Arg.Any<CancellationToken>())
            .Returns(new ValueTask<GroupSummary>(answer.Task));
        _desktop.Host.ClearReceivedCalls();

        Task running = picker.Conversion.ConvertCommand.ExecuteAsync(CancellationToken.None).AsTask();
        await picker.Conversion.ConvertCommand.ExecuteAsync(CancellationToken.None);
        await picker.RefreshCommand.ExecuteAsync(CancellationToken.None);
        bool wasRunning = picker.Conversion.IsRunning;
        await _desktop.Host.DidNotReceive().GetGroupsAsync(Arg.Any<CancellationToken>());
        answer.SetResult(Supergroup);
        await running;

        Assert.True(wasRunning);
        Assert.False(picker.Conversion.IsRunning);
        await _desktop.Host.Received(1).ConvertGroupAsync(Samples.BasicGroupId, Arg.Any<CancellationToken>());
    }

    public void Dispose() => _desktop.Dispose();

    private async ValueTask<GroupPickerViewModel> OpenPickerAsync()
    {
        await _desktop.OpenAsync(ConnectionState.Connected);
        _desktop.Navigator.OpenGroupChange(Samples.Bookstore);
        GroupPickerViewModel picker = _desktop.GetPage<GroupPageViewModel>().Picker;
        picker.SelectedRow = picker.Rows.Single(row => row.Group.Id == Samples.BasicGroupId);
        return picker;
    }

    private void SetConfirmed(bool isConfirmed)
    {
        _desktop.ConfirmationDialog.ConfirmAsync(Arg.Any<ConfirmationRequest>(), Arg.Any<CancellationToken>())
            .Returns(isConfirmed);
    }

    private void SetConverted()
    {
        _desktop.Host.ConvertGroupAsync(Samples.BasicGroupId, Arg.Any<CancellationToken>()).Returns(Supergroup);
    }

    private void SetGroups(IReadOnlyList<GroupSummary> groups)
    {
        _desktop.Host.GetGroupsAsync(Arg.Any<CancellationToken>()).Returns(groups);
    }
}
