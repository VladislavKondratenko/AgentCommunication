namespace AgentCommunication.Desktop.Features.Workspace.Navigation;

/// <summary>Переходи між сторінками: сторінка просить, а відкриває робоча частина вікна.</summary>
internal interface IWorkspaceNavigator
{
    public event EventHandler<WorkspaceTarget>? Requested;
    public void OpenStart();
    public void OpenProject(string repositoryName);
    public void OpenGroupChange(string repositoryName);
    public void OpenNewProject();
    public void OpenAccount();
}
