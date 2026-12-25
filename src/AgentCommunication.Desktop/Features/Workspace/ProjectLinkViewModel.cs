using AgentCommunication.Desktop.Features.Projects;
using AgentCommunication.Desktop.Features.Projects.Details;
using AgentCommunication.Desktop.Features.Workspace.Navigation;
using AgentCommunication.Desktop.Resources;
using AgentCommunication.Domain.Projects;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AgentCommunication.Desktop.Features.Workspace;

/// <summary>Проєкт у навігації: назва й витрата, а коли агенти не пишуть — причина словом.</summary>
internal sealed class ProjectLinkViewModel : ObservableObject
{
    private readonly IProjectUsageBuilder _usageBuilder;

    private ProjectUsage _usage;
    private bool _isCurrent;

    public ProjectLinkViewModel(ProjectSummary project, IProjectUsageBuilder usageBuilder, IWorkspaceNavigator navigator)
    {
        _usageBuilder = usageBuilder;
        _usage = usageBuilder.Build(project);
        RepositoryName = project.RepositoryName;
        OpenCommand = new RelayCommand(() => navigator.OpenProject(RepositoryName));
    }

    public string RepositoryName { get; }
    public string Title => RepositoryTitle.Extract(RepositoryName);
    public string Initial => RepositoryTitle.ExtractInitial(Title);
    public bool IsWarning => _usage.IsWarning;
    public string Details => IsWarning ? ProjectUsageText.GetStateText(_usage.State) : Texts.FormatUsageShort(_usage.SentCount, _usage.Capacity);
    public string AccessibleName => $"{Title}, {Details}";
    public IRelayCommand OpenCommand { get; }

    public bool IsCurrent
    {
        get => _isCurrent;
        set => SetProperty(ref _isCurrent, value);
    }

    public void Apply(ProjectSummary project)
    {
        ProjectUsage usage = _usageBuilder.Build(project);
        if (usage != _usage)
        {
            _usage = usage;
            OnPropertyChanged(string.Empty);
        }
    }
}
