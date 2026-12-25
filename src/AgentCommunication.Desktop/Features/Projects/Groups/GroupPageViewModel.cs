using AgentCommunication.Desktop.Features.Shared.Hosting;
using AgentCommunication.Desktop.Features.Workspace.Navigation;
using AgentCommunication.Desktop.Resources;
using AgentCommunication.Protocol.Window;
using CommunityToolkit.Mvvm.Input;

namespace AgentCommunication.Desktop.Features.Projects.Groups;

/// <summary>Заміна групи наявного проєкту.</summary>
internal sealed class GroupPageViewModel : HostScreenViewModel
{
    private readonly string _repositoryName;
    private readonly IWindowHost _host;
    private readonly IHostMonitor _monitor;
    private readonly IWorkspaceNavigator _navigator;

    public GroupPageViewModel(
        string repositoryName,
        IWindowHost host,
        IHostMonitor monitor,
        IHostActionRunner runner,
        IWorkspaceNavigator navigator,
        GroupPickerViewModel picker)
        : base(runner)
    {
        _repositoryName = repositoryName;
        _host = host;
        _monitor = monitor;
        _navigator = navigator;
        Picker = picker;
        LoadCommand = new(token => picker.LoadForAsync(RepositoryTitle.Extract(repositoryName), token));
        SaveCommand = new(SaveAsync, () => picker.SelectedSupergroup is not null);
        CancelCommand = new RelayCommand(() => navigator.OpenProject(repositoryName));
        picker.SelectionChanged += (_, _) => SaveCommand.RaiseCanExecuteChanged();
    }

    public GroupPickerViewModel Picker { get; }
    public string Title => Texts.FormatGroupPageTitle(RepositoryTitle.Extract(_repositoryName));
    public AsyncCommand LoadCommand { get; }
    public AsyncCommand SaveCommand { get; }
    public IRelayCommand CancelCommand { get; }

    private async ValueTask SaveAsync(CancellationToken cancellationToken)
    {
        if (Picker.SelectedSupergroup is not { } group)
        {
            return;
        }

        ProjectChange change = new() { RepositoryName = _repositoryName, GroupId = group.Id };
        bool isSaved = await RunAsync(token => _host.UpdateProjectAsync(change, token), cancellationToken);
        if (isSaved)
        {
            await _monitor.FetchAsync(cancellationToken);
            _navigator.OpenProject(_repositoryName);
        }
    }
}
