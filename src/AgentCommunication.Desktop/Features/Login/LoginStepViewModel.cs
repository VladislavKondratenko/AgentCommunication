using AgentCommunication.Desktop.Features.Shared.Hosting;
using AgentCommunication.Domain.Connection;

namespace AgentCommunication.Desktop.Features.Login;

/// <summary>Крок майстра: показує власну помилку дії або ту, яку повідомив Telegram.</summary>
internal abstract class LoginStepViewModel : HostScreenViewModel
{
    protected LoginStepViewModel(IHostActionRunner runner)
        : base(runner)
    {
    }

    public virtual void ApplyStatus(ConnectionStatus status) => ReportStatusError(status.ErrorText);
}
