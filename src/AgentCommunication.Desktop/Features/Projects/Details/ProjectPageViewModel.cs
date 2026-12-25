using AgentCommunication.Desktop.Features.Shared.Dialogs;
using AgentCommunication.Desktop.Features.Shared.Hosting;
using AgentCommunication.Desktop.Features.Workspace.Navigation;
using AgentCommunication.Desktop.Resources;
using AgentCommunication.Domain.Projects;
using AgentCommunication.Protocol.Window;
using CommunityToolkit.Mvvm.Input;

namespace AgentCommunication.Desktop.Features.Projects.Details;

internal sealed class ProjectPageViewModel : HostScreenViewModel
{
    private readonly IWindowHost _host;
    private readonly IHostMonitor _monitor;
    private readonly IProjectUsageBuilder _usageBuilder;
    private readonly IConfirmationDialog _confirmationDialog;

    private ProjectSummary _project;
    private ProjectUsage _usage;

    public ProjectPageViewModel(
        ProjectSummary project,
        IWindowHost host,
        IHostMonitor monitor,
        IHostActionRunner runner,
        IProjectUsageBuilder usageBuilder,
        IConfirmationDialog confirmationDialog,
        IWorkspaceNavigator navigator)
        : base(runner)
    {
        _project = project;
        _host = host;
        _monitor = monitor;
        _usageBuilder = usageBuilder;
        _confirmationDialog = confirmationDialog;
        _usage = usageBuilder.Build(project);
        DailyLimit = new(project.DailyLimit, SaveDailyLimitAsync);
        Pause = new(project.IsPaused, SavePauseAsync);
        Hooks = new(project.AreHooksInstalled, SaveHooksAsync);
        AddExtraCommand = new(AddExtraAsync);
        RemoveCommand = new(RemoveAsync);
        ResumeCommand = new RelayCommand(() => Pause.Value = false);
        ChangeGroupCommand = new RelayCommand(() => navigator.OpenGroupChange(_project.RepositoryName));
    }

    public HostSetting<int> DailyLimit { get; }
    public HostSetting<bool> Pause { get; }
    public HostSetting<bool> Hooks { get; }
    public AsyncCommand AddExtraCommand { get; }
    public AsyncCommand RemoveCommand { get; }
    public IRelayCommand ResumeCommand { get; }
    public IRelayCommand ChangeGroupCommand { get; }

    public string RepositoryName => _project.RepositoryName;
    public string Title => RepositoryTitle.Extract(_project.RepositoryName);
    public string Folder => _project.Folder;
    public string GroupTitle => _project.GroupTitle;
    public ProjectUsage Usage => _usage;
    public string CapacityText => Texts.FormatOfCapacity(_usage.Capacity);
    public string LeftText => Texts.FormatLeftToday(_usage.LeftCount);
    public string StateText => ProjectUsageText.GetStateText(_usage.State);
    public string? NoteText => ProjectUsageText.FindNoteText(_usage.State);
    public int ReachableChatCount => _project.ReachableChatCount;
    public string ReachableChatsHint => ProjectChatsText.GetHint(_project);
    public string? RecentChatsText => ProjectChatsText.FindRecentText(_project);
    public string OrchestratorText => ProjectChatsText.GetOrchestratorText(_project.Orchestrator);
    public bool IsTaskUnseen => ProjectChatsText.IsTaskUnseen(_project);
    public bool CanResume => _usage.State == ProjectUsageState.Paused;
    public bool CanAddExtra => _usage.State is ProjectUsageState.NearLimit or ProjectUsageState.LimitReached;

    // Порожня назва властивості означає «змінилося все»: опитування приносить проєкт цілим.
    public void Apply(ProjectSummary project)
    {
        DailyLimit.Apply(project.DailyLimit);
        Pause.Apply(project.IsPaused);
        Hooks.Apply(project.AreHooksInstalled);
        if (project == _project)
        {
            return;
        }

        _project = project;
        _usage = _usageBuilder.Build(project);
        OnPropertyChanged(string.Empty);
    }

    private async ValueTask<bool> SaveDailyLimitAsync(int dailyLimit, CancellationToken cancellationToken)
    {
        ProjectChange change = new() { RepositoryName = RepositoryName, DailyLimit = dailyLimit };
        return await SaveAsync(token => _host.UpdateProjectAsync(change, token), cancellationToken);
    }

    private async ValueTask<bool> SavePauseAsync(bool isPaused, CancellationToken cancellationToken)
    {
        ProjectChange change = new() { RepositoryName = RepositoryName, IsPaused = isPaused };
        return await SaveAsync(token => _host.UpdateProjectAsync(change, token), cancellationToken);
    }

    private async ValueTask<bool> SaveHooksAsync(bool areInstalled, CancellationToken cancellationToken)
    {
        ProjectChange change = new() { RepositoryName = RepositoryName, AreHooksInstalled = areInstalled };
        return await SaveAsync(token => _host.UpdateProjectAsync(change, token), cancellationToken);
    }

    private async ValueTask AddExtraAsync(CancellationToken cancellationToken)
    {
        await SaveAsync(token => _host.AddExtraForTodayAsync(RepositoryName, token), cancellationToken);
    }

    private async ValueTask RemoveAsync(CancellationToken cancellationToken)
    {
        ConfirmationRequest request = new()
        {
            Title = Texts.FormatRemoveConfirmTitle(Title),
            Text = Texts.FormatRemoveConfirmText(GroupTitle),
            ActionText = Texts.Remove,
        };

        bool isConfirmed = await _confirmationDialog.ConfirmAsync(request, cancellationToken);
        if (isConfirmed)
        {
            await SaveAsync(token => _host.RemoveProjectAsync(RepositoryName, token), cancellationToken);
        }
    }

    private async ValueTask<bool> SaveAsync(Func<CancellationToken, ValueTask> action, CancellationToken cancellationToken)
    {
        bool isSaved = await RunAsync(action, cancellationToken);
        if (isSaved)
        {
            await _monitor.FetchAsync(cancellationToken);
        }

        return isSaved;
    }
}
