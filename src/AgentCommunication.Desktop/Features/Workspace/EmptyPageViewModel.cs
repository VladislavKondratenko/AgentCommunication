using AgentCommunication.Desktop.Features.Workspace.Navigation;
using CommunityToolkit.Mvvm.Input;

namespace AgentCommunication.Desktop.Features.Workspace;

internal sealed class EmptyPageViewModel
{
    public EmptyPageViewModel(IWorkspaceNavigator navigator)
    {
        AddProjectCommand = new RelayCommand(navigator.OpenNewProject);
    }

    public IRelayCommand AddProjectCommand { get; }
}
