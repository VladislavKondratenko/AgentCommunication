using System.Collections.ObjectModel;
using AgentCommunication.Desktop.Features.Account;
using AgentCommunication.Desktop.Features.Projects.Details;
using AgentCommunication.Desktop.Features.Shared.Hosting;
using AgentCommunication.Desktop.Features.Workspace.Navigation;
using AgentCommunication.Domain.Connection;
using AgentCommunication.Domain.Projects;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AgentCommunication.Desktop.Features.Workspace;

/// <summary>Головне вікно після входу: навігація ліворуч і одна сторінка праворуч.</summary>
internal sealed class WorkspaceViewModel : ObservableObject
{
    private readonly IWorkspacePageFactory _pageFactory;
    private readonly IProjectUsageBuilder _usageBuilder;
    private readonly IWorkspaceNavigator _navigator;

    private HostSnapshot _snapshot = new();
    private WorkspaceTarget _target = new() { Kind = WorkspacePageKind.Start };
    private object? _page;

    public WorkspaceViewModel(
        IWorkspacePageFactory pageFactory,
        IProjectUsageBuilder usageBuilder,
        IWorkspaceNavigator navigator)
    {
        _pageFactory = pageFactory;
        _usageBuilder = usageBuilder;
        _navigator = navigator;
        OpenNewProjectCommand = new RelayCommand(navigator.OpenNewProject);
        OpenAccountCommand = new RelayCommand(navigator.OpenAccount);
        navigator.Requested += (_, target) => OpenPage(target);
    }

    public ObservableCollection<ProjectLinkViewModel> Projects { get; } = [];
    public IRelayCommand OpenNewProjectCommand { get; }
    public IRelayCommand OpenAccountCommand { get; }

    public bool IsDisconnected => _snapshot.Connection?.State != ConnectionState.Connected;
    public string? AccountDetails => IsDisconnected ? ConnectionText.Format(_snapshot.Connection) : _snapshot.Connection?.AccountName;
    public bool HasProjects => Projects.Count > 0;
    public bool CanOpenNewProject => _target.Kind != WorkspacePageKind.Start;
    public bool IsNewProjectCurrent => _target.Kind == WorkspacePageKind.NewProject;
    public bool IsAccountCurrent => _target.Kind == WorkspacePageKind.Account;

    public object? Page
    {
        get => _page;
        private set => SetProperty(ref _page, value);
    }

    public void Apply(HostSnapshot snapshot)
    {
        _snapshot = snapshot;
        UpdateLinks(snapshot.Projects);

        bool isProjectGone = _target.RepositoryName is not null && FindProject(_target.RepositoryName) is null;
        bool isStartOutdated = _target.Kind == WorkspacePageKind.Start && HasProjects;
        if (Page is null || isProjectGone || isStartOutdated)
        {
            _navigator.OpenStart();
        }

        ApplyToPage();
        OnPropertyChanged(string.Empty);
    }

    // Зв'язок обірвався й відновлюється: сторінка лишається, а чий це акаунт, пам'ятаємо з попереднього опитування.
    public void ApplyDisconnected(HostSnapshot snapshot)
    {
        ConnectionStatus? known = _snapshot.Connection;
        ConnectionStatus? merged = snapshot.Connection is null ? null : snapshot.Connection with
        {
            AccountName = snapshot.Connection.AccountName ?? known?.AccountName,
            MaskedApiId = snapshot.Connection.MaskedApiId ?? known?.MaskedApiId,
        };
        HostSnapshot knownSnapshot = snapshot with { Connection = merged };
        Apply(knownSnapshot);
    }

    // Після виходу з акаунта відкритої сторінки не лишаємо: наступний вхід може бути з іншого акаунта.
    public void Reset()
    {
        _target = new() { Kind = WorkspacePageKind.Start };
        Page = null;
    }

    private void OpenPage(WorkspaceTarget target)
    {
        _target = ResolveTarget(target);
        ProjectSummary? project = FindProject(_target.RepositoryName);
        Page = project is null ? _pageFactory.CreatePage(_target.Kind) : _pageFactory.CreateProjectPage(_target.Kind, project);

        ApplyToPage();
        UpdateCurrentLink();
        OnPropertyChanged(string.Empty);
    }

    // Проєкту вже немає або просять початок: перший проєкт, а якщо їх немає — запрошення додати.
    private WorkspaceTarget ResolveTarget(WorkspaceTarget target)
    {
        bool isProjectGone = target.RepositoryName is not null && FindProject(target.RepositoryName) is null;
        if (isProjectGone is false && target.Kind != WorkspacePageKind.Start)
        {
            return target;
        }

        return _snapshot.Projects.Count == 0
            ? new() { Kind = WorkspacePageKind.Start }
            : new() { Kind = WorkspacePageKind.Project, RepositoryName = _snapshot.Projects[0].RepositoryName };
    }

    private ProjectSummary? FindProject(string? repositoryName)
    {
        return _snapshot.Projects.FirstOrDefault(project => project.RepositoryName == repositoryName);
    }

    private void ApplyToPage()
    {
        if (Page is ProjectPageViewModel projectPage && FindProject(_target.RepositoryName) is { } project)
        {
            projectPage.Apply(project);
        }

        if (Page is AccountPageViewModel accountPage)
        {
            accountPage.Apply(_snapshot);
        }
    }

    private void UpdateLinks(IReadOnlyList<ProjectSummary> projects)
    {
        IEnumerable<string> shownNames = Projects.Select(link => link.RepositoryName);
        IEnumerable<string> names = projects.Select(project => project.RepositoryName);
        bool isSameList = shownNames.SequenceEqual(names);
        if (isSameList is false)
        {
            // Перебудовуємо лише за зміни складу, щоб щосекундне опитування не збивало фокус клавіатури.
            Projects.Clear();
            foreach (ProjectSummary project in projects)
            {
                Projects.Add(new(project, _usageBuilder, _navigator));
            }
        }

        foreach ((ProjectLinkViewModel link, ProjectSummary project) in Projects.Zip(projects))
        {
            link.Apply(project);
        }

        UpdateCurrentLink();
    }

    private void UpdateCurrentLink()
    {
        foreach (ProjectLinkViewModel link in Projects)
        {
            link.IsCurrent = link.RepositoryName == _target.RepositoryName;
        }
    }
}
