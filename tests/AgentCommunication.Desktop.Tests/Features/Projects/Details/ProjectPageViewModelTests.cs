using AgentCommunication.Desktop.Features.Projects.Details;
using AgentCommunication.Desktop.Features.Shared.Dialogs;
using AgentCommunication.Desktop.Features.Workspace;
using AgentCommunication.Desktop.Tests.Mocks;
using AgentCommunication.Domain.Connection;
using AgentCommunication.Domain.Errors;
using AgentCommunication.Domain.Projects;
using AgentCommunication.Protocol.Window;
using NSubstitute;
using Xunit;

namespace AgentCommunication.Desktop.Tests.Features.Projects.Details;

public sealed class ProjectPageViewModelTests : IDisposable
{
    private readonly DesktopFixture _desktop = new();

    [Fact(DisplayName = "Зміна ліміту, паузи й хуків надсилає лише змінений параметр")]
    public async Task Settings_WhenChanged_AreSaved()
    {
        const int newLimit = 55;
        ProjectChange limitChange = new() { RepositoryName = Samples.Bookstore, DailyLimit = newLimit };
        ProjectChange pauseChange = new() { RepositoryName = Samples.Bookstore, IsPaused = true };
        ProjectChange hooksChange = new() { RepositoryName = Samples.Bookstore, AreHooksInstalled = false };
        ProjectPageViewModel page = await OpenPageAsync();

        page.DailyLimit.Value = newLimit;
        page.Pause.Value = true;
        page.Hooks.Value = false;

        await AssertChangeSentAsync(limitChange);
        await AssertChangeSentAsync(pauseChange);
        await AssertChangeSentAsync(hooksChange);
    }

    [Fact(DisplayName = "Хуки не поставилися: причина на екрані, перемикач повертається")]
    public async Task Hooks_WhenRefused_ShowReason()
    {
        const string reason = "Файл налаштувань пошкоджено.";
        DomainException refusal = new(ErrorCode.InvalidInput, reason);
        _desktop.Host.UpdateProjectAsync(Arg.Any<ProjectChange>(), Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromException(refusal));
        ProjectPageViewModel page = await OpenPageAsync();

        page.Hooks.Value = false;

        Assert.Equal(reason, page.ErrorText);
        Assert.True(page.Hooks.Value);
    }

    [Fact(DisplayName = "Чатів на зв'язку не лишилося: відкрита сторінка показує нуль і підказку")]
    public async Task ReachableChats_WhenGone_ShowHint()
    {
        ProjectPageViewModel page = await OpenPageAsync();
        int countBefore = page.ReachableChatCount;
        string hintBefore = page.ReachableChatsHint;
        ProjectSummary unreachable = Samples.Projects[0] with { ReachableChatCount = 0 };
        _desktop.SetProjects(unreachable);

        await _desktop.Monitor.FetchAsync(CancellationToken.None);

        Assert.Equal(Samples.Projects[0].ReachableChatCount, countBefore);
        Assert.Equal(0, page.ReachableChatCount);
        Assert.NotEqual(hintBefore, page.ReachableChatsHint);
        Assert.True(page.IsTaskUnseen);
    }

    [Theory(DisplayName = "Рядок «Оркестратор» каже, хто отримає задачу (X44)")]
    [InlineData(OrchestratorState.None, "Не призначено: задачу отримає чат, що працював останнім")]
    [InlineData(OrchestratorState.Reachable, "На зв'язку")]
    [InlineData(OrchestratorState.Unreachable, "Чат закрито, задачі чекають на нього")]
    public async Task OrchestratorText_WhenStateVaries(OrchestratorState state, string expected)
    {
        ProjectSummary project = Samples.Projects[0] with { Orchestrator = state };
        _desktop.SetProjects(project);

        ProjectPageViewModel page = await OpenPageAsync();

        Assert.Equal(expected, page.OrchestratorText);
    }

    [Theory(DisplayName = "Підказка про чати правдива з оркестратором: будиться він, а закритого інші не замінять (X44)")]
    [InlineData(OrchestratorState.None, 1, "що працював останнім")]
    [InlineData(OrchestratorState.None, 0, "ніхто не побачить")]
    [InlineData(OrchestratorState.Reachable, 1, "розбудить оркестратора")]
    [InlineData(OrchestratorState.Unreachable, 1, "побачить лише оркестратор")]
    [InlineData(OrchestratorState.Unreachable, 0, "побачить лише оркестратор")]
    public async Task ReachableChatsHint_WhenOrchestratorVaries(OrchestratorState state, int reachableCount, string expected)
    {
        ProjectSummary project = Samples.Projects[0] with { Orchestrator = state, ReachableChatCount = reachableCount };
        _desktop.SetProjects(project);

        ProjectPageViewModel page = await OpenPageAsync();

        Assert.Contains(expected, page.ReachableChatsHint, StringComparison.Ordinal);
    }

    [Theory(DisplayName = "Попередження — лише коли нову задачу зараз ніхто не побачить")]
    [InlineData(OrchestratorState.None, 1, false)]
    [InlineData(OrchestratorState.None, 0, true)]
    [InlineData(OrchestratorState.Reachable, 1, false)]
    [InlineData(OrchestratorState.Unreachable, 1, true)]
    public async Task IsTaskUnseen_WhenOrchestratorVaries(OrchestratorState state, int reachableCount, bool expected)
    {
        ProjectSummary project = Samples.Projects[0] with { Orchestrator = state, ReachableChatCount = reachableCount };
        _desktop.SetProjects(project);

        ProjectPageViewModel page = await OpenPageAsync();

        Assert.Equal(expected, page.IsTaskUnseen);
    }

    [Fact(DisplayName = "Розбудити нікого, але чат нещодавно працював: попередження немає, видно, коли він звертався")]
    public async Task ReachableChats_WhenOnlyRecent_ShowRecent()
    {
        const int minutes = 7;
        ProjectSummary busy = Samples.Projects[0] with
        {
            ReachableChatCount = 0, RecentChatCount = 1, MinutesSinceRecentChat = minutes,
        };
        _desktop.SetProjects(busy);

        ProjectPageViewModel page = await OpenPageAsync();

        Assert.False(page.IsTaskUnseen);
        Assert.Contains($"{minutes}", page.RecentChatsText, StringComparison.Ordinal);
    }

    [Fact(DisplayName = "«Додати 10» просить фоновий процес розширити сьогоднішній ліміт")]
    public async Task AddExtra_CallsHost()
    {
        ProjectPageViewModel page = await OpenPageAsync();

        await page.AddExtraCommand.ExecuteAsync(CancellationToken.None);

        await _desktop.Host.Received(1).AddExtraForTodayAsync(Samples.Bookstore, Arg.Any<CancellationToken>());
    }

    [Fact(DisplayName = "Без підтвердження проєкт не прибирається")]
    public async Task Remove_WhenNotConfirmed_KeepsProject()
    {
        ProjectPageViewModel page = await OpenPageAsync();

        await page.RemoveCommand.ExecuteAsync(CancellationToken.None);

        await _desktop.Host.DidNotReceive().RemoveProjectAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact(DisplayName = "Останній проєкт прибрано: вікно запрошує додати перший")]
    public async Task Remove_WhenLast_OpensEmptyPage()
    {
        _desktop.ConfirmationDialog.ConfirmAsync(Arg.Any<ConfirmationRequest>(), Arg.Any<CancellationToken>()).Returns(true);
        ProjectPageViewModel page = await OpenPageAsync();
        _desktop.SetProjects();

        await page.RemoveCommand.ExecuteAsync(CancellationToken.None);

        await _desktop.Host.Received(1).RemoveProjectAsync(Samples.Bookstore, Arg.Any<CancellationToken>());
        Assert.IsType<EmptyPageViewModel>(_desktop.Workspace.Page);
    }

    public void Dispose() => _desktop.Dispose();

    private async ValueTask<ProjectPageViewModel> OpenPageAsync()
    {
        await _desktop.OpenAsync(ConnectionState.Connected);
        return _desktop.GetPage<ProjectPageViewModel>();
    }

    private async ValueTask AssertChangeSentAsync(ProjectChange change)
    {
        await _desktop.Host.Received(1).UpdateProjectAsync(change, Arg.Any<CancellationToken>());
    }
}
