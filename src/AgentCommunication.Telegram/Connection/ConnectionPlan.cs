using AgentCommunication.Domain.Connection;
using AgentCommunication.Telegram.Notices;

namespace AgentCommunication.Telegram.Connection;

/// <summary>Що робити фоновому циклу.</summary>
internal sealed record class ConnectionPlan
{
    public required ApiKey Key { get; init; }
    public required ConnectionMode Mode { get; init; }
    public string? Phone { get; init; }
    /// <summary>Чому вхід почато заново; показується, доки людина не ввійде.</summary>
    public Notice? Notice { get; init; }

    // Ключ і номер телефону не друкуються (A10, A15).
    public override string ToString() => $"{nameof(ConnectionPlan)} {Mode}";
}
