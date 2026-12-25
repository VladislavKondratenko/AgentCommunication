using AgentCommunication.Domain.Connection;
using AgentCommunication.Telegram.Gateway;
using AgentCommunication.Telegram.Notices;

namespace AgentCommunication.Telegram.Connection;

/// <summary>Стан без тексту: мову знає лише той, хто читає (X27).</summary>
internal sealed record class StatusSnapshot
{
    public required ConnectionState State { get; init; }
    public string? QrLoginUrl { get; init; }
    public TelegramAccount? Account { get; init; }
    public Notice? Notice { get; init; }

    // QR-посилання впускає в акаунт, тож не друкується (A10).
    public override string ToString() => $"{nameof(StatusSnapshot)} {State}";
}
