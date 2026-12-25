using AgentCommunication.Desktop.Features.Workspace.Navigation;
using AgentCommunication.Domain.Projects;

namespace AgentCommunication.Desktop.Features.Workspace;

/// <summary>Створює модель сторінки; проєкт потрібен лише сторінкам проєкту.</summary>
internal interface IWorkspacePageFactory
{
    public object CreatePage(WorkspacePageKind kind);
    public object CreateProjectPage(WorkspacePageKind kind, ProjectSummary project);
}
