namespace AgentCommunication.Desktop.Features.Workspace.Navigation;

internal sealed class WorkspaceNavigator : IWorkspaceNavigator
{
    public event EventHandler<WorkspaceTarget>? Requested;

    public void OpenStart() => RequestPage(WorkspacePageKind.Start, null);

    public void OpenProject(string repositoryName) => RequestPage(WorkspacePageKind.Project, repositoryName);

    public void OpenGroupChange(string repositoryName) => RequestPage(WorkspacePageKind.GroupChange, repositoryName);

    public void OpenNewProject() => RequestPage(WorkspacePageKind.NewProject, null);

    public void OpenAccount() => RequestPage(WorkspacePageKind.Account, null);

    private void RequestPage(WorkspacePageKind kind, string? repositoryName)
    {
        WorkspaceTarget target = new() { Kind = kind, RepositoryName = repositoryName };
        Requested?.Invoke(this, target);
    }
}
