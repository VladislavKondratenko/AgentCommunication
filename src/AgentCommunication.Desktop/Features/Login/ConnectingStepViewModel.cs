using AgentCommunication.Desktop.Features.Shared.Hosting;

namespace AgentCommunication.Desktop.Features.Login;

internal sealed class ConnectingStepViewModel : LoginStepViewModel
{
    public ConnectingStepViewModel(IHostActionRunner runner)
        : base(runner)
    {
    }
}
