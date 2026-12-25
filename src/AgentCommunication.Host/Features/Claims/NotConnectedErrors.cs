using AgentCommunication.Domain.Connection;
using AgentCommunication.Domain.Errors;
using AgentCommunication.Host.Resources;

namespace AgentCommunication.Host.Features.Claims;

/// <summary>Відмова без з'єднання: увійти просимо лише тоді, коли входу справді немає.</summary>
internal static class NotConnectedErrors
{
    public static DomainException BuildException(ConnectionState state)
    {
        string message = state switch
        {
            // Connected тут означає, що зв'язок обірвався або відновився, доки виконувалася дія.
            ConnectionState.Unknown or ConnectionState.Connecting or ConnectionState.Connected =>
                Texts.Claims_StillConnecting,
            // Мережі може не бути й за збереженого входу, тож увійти не просимо.
            ConnectionState.Failed => Texts.Claims_ConnectionFailed,
            _ => Texts.Claims_NotConnected,
        };

        return new(ErrorCode.NotConnected, message);
    }
}
