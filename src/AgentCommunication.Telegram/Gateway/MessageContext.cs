using TL;

namespace AgentCommunication.Telegram.Gateway;

/// <summary>Що потрібно, аби прочитати повідомлення: люди з тієї самої відповіді Telegram і власник акаунта, що увійшов.</summary>
internal sealed record class MessageContext
{
    public required IPeerResolver Peers { get; init; }
    public required User Owner { get; init; }
}
