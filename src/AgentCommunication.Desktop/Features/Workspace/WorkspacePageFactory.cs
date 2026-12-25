using AgentCommunication.Desktop.Features.Account;
using AgentCommunication.Desktop.Features.Projects.Create;
using AgentCommunication.Desktop.Features.Projects.Details;
using AgentCommunication.Desktop.Features.Projects.Groups;
using AgentCommunication.Desktop.Features.Workspace.Navigation;
using AgentCommunication.Domain.Projects;
using Microsoft.Extensions.DependencyInjection;

namespace AgentCommunication.Desktop.Features.Workspace;

internal sealed class WorkspacePageFactory : IWorkspacePageFactory
{
    private const string UnknownPageText = "Невідома сторінка вікна.";

    private readonly IServiceProvider _services;

    public WorkspacePageFactory(IServiceProvider services)
    {
        _services = services;
    }

    public object CreatePage(WorkspacePageKind kind)
    {
        return kind switch
        {
            WorkspacePageKind.Start => _services.GetRequiredService<EmptyPageViewModel>(),
            WorkspacePageKind.NewProject => _services.GetRequiredService<NewProjectViewModel>(),
            WorkspacePageKind.Account => _services.GetRequiredService<AccountPageViewModel>(),
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, UnknownPageText),
        };
    }

    public object CreateProjectPage(WorkspacePageKind kind, ProjectSummary project)
    {
        return kind switch
        {
            WorkspacePageKind.Project => ActivatorUtilities.CreateInstance<ProjectPageViewModel>(_services, project),
            WorkspacePageKind.GroupChange => CreateGroupPage(project.RepositoryName),
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, UnknownPageText),
        };
    }

    private GroupPageViewModel CreateGroupPage(string repositoryName)
    {
        GroupPageViewModel page = ActivatorUtilities.CreateInstance<GroupPageViewModel>(_services, repositoryName);
        page.LoadCommand.Execute(null);
        return page;
    }
}
