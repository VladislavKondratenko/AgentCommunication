using AgentCommunication.Desktop.Resources;
using AgentCommunication.Domain.Connection;

namespace AgentCommunication.Desktop.Features.Shared.Hosting;

/// <summary>Стан з'єднання словом для навігації й екрана «Telegram».</summary>
internal static class ConnectionText
{
    public static string Format(ConnectionStatus? connection)
    {
        return connection?.State switch
        {
            ConnectionState.Connected => Texts.Connected,
            ConnectionState.Failed => Texts.Disconnected,
            _ => Texts.Reconnecting,
        };
    }
}
