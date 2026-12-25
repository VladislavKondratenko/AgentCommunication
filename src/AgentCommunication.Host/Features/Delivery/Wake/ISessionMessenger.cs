using AgentCommunication.Protocol.Agents;

namespace AgentCommunication.Host.Features.Delivery.Wake;

/// <summary>
/// Пише в канал чату Claude Code; лише реалізація знає його формат. Недосяжний чат — це false, а не виняток: подробиці
/// могли б розкрити адресу каналу (A10).
/// </summary>
internal interface ISessionMessenger
{
    public ValueTask<bool> TrySendAsync(SessionLink link, string text, CancellationToken cancellationToken);

    /// <summary>Лише підключається й закриває: чат нічого не помічає.</summary>
    public ValueTask<bool> IsAliveAsync(SessionLink link, CancellationToken cancellationToken);
}
