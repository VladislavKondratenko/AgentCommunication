using AgentCommunication.Desktop.Features.Shared.Hosting;
using AgentCommunication.Desktop.Resources;
using AgentCommunication.Domain.Connection;

namespace AgentCommunication.Desktop.Features.Tray;

/// <summary>Стан усієї утиліти одним словом для підказки значка.</summary>
internal static class TrayStateText
{
    public static string Format(HostSnapshot snapshot)
    {
        return snapshot.Connection?.State switch
        {
            null or ConnectionState.Failed => Texts.Disconnected,
            ConnectionState.Unknown or ConnectionState.Connecting => Texts.Reconnecting,
            ConnectionState.Connected when snapshot.IsEveryProjectPaused => Texts.StatePaused,
            ConnectionState.Connected => Texts.StateWorking,
            _ => Texts.SignInNeeded,
        };
    }
}
