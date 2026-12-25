using AgentCommunication.Desktop.Features.Projects.Groups;
using AgentCommunication.Desktop.Features.Shared.Dialogs;
using AgentCommunication.Desktop.Features.Shared.Hosting;
using AgentCommunication.Desktop.Features.Workspace.Navigation;
using AgentCommunication.Desktop.Resources;
using AgentCommunication.Domain.Projects;
using AgentCommunication.Protocol.Window;
using CommunityToolkit.Mvvm.Input;

namespace AgentCommunication.Desktop.Features.Projects.Create;

internal sealed class NewProjectViewModel : HostScreenViewModel
{
    private readonly IWindowHost _host;
    private readonly IHostMonitor _monitor;
    private readonly IFolderPicker _folderPicker;
    private readonly IWorkspaceNavigator _navigator;

    private RepositoryInfo? _repository;
    private bool _areHooksWanted = true;

    public NewProjectViewModel(
        IWindowHost host,
        IHostMonitor monitor,
        IHostActionRunner runner,
        IFolderPicker folderPicker,
        IWorkspaceNavigator navigator,
        GroupPickerViewModel picker)
        : base(runner)
    {
        _host = host;
        _monitor = monitor;
        _folderPicker = folderPicker;
        _navigator = navigator;
        Picker = picker;
        PickFolderCommand = new(PickFolderAsync);
        AddCommand = new(AddAsync, () => HasRepository && picker.SelectedSupergroup is not null);
        CancelCommand = new RelayCommand(navigator.OpenStart);
        picker.SelectionChanged += (_, _) => AddCommand.RaiseCanExecuteChanged();
    }

    public GroupPickerViewModel Picker { get; }
    public AsyncCommand PickFolderCommand { get; }
    public AsyncCommand AddCommand { get; }
    public IRelayCommand CancelCommand { get; }

    public bool AreHooksWanted
    {
        get => _areHooksWanted;
        set => SetProperty(ref _areHooksWanted, value);
    }

    public bool HasRepository => _repository is not null;
    public string RepositoryHeading => _repository is null ? Texts.Repository : RepositoryTitle.Extract(_repository.Name);
    public string RepositoryDetails => _repository is null ? Texts.RepositoryHint : FormatDetails(_repository);

    private static string FormatDetails(RepositoryInfo repository)
    {
        bool hasOwner = repository.Name != RepositoryTitle.Extract(repository.Name);
        return hasOwner ? $"{repository.Name}, {repository.Folder}" : repository.Folder;
    }

    private async ValueTask PickFolderAsync(CancellationToken cancellationToken)
    {
        string? folder = null;
        bool isPicked = await RunAsync(async token => folder = await _folderPicker.PickAsync(token), cancellationToken);
        if (isPicked is false || folder is null)
        {
            return;
        }

        RepositoryInfo? repository = null;
        bool isFound = await RunAsync(async token => repository = await _host.GetRepositoryAsync(folder, token), cancellationToken);
        if (isFound is false || repository is null)
        {
            return;
        }

        _repository = repository;
        OnPropertyChanged(string.Empty);
        await Picker.LoadForAsync(RepositoryHeading, cancellationToken);
        AddCommand.RaiseCanExecuteChanged();
    }

    private async ValueTask AddAsync(CancellationToken cancellationToken)
    {
        if (_repository is not { } repository || Picker.SelectedSupergroup is not { } group)
        {
            return;
        }

        NewProject project = new()
        {
            Folder = repository.Folder,
            GroupId = group.Id,
            AreHooksInstalled = AreHooksWanted,
        };
        bool isAdded = await RunAsync(token => _host.AddProjectAsync(project, token), cancellationToken);
        if (isAdded)
        {
            await _monitor.FetchAsync(cancellationToken);
            _navigator.OpenProject(repository.Name);
        }
    }
}
