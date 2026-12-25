namespace AgentCommunication.Host.Features.Delivery.Wake;

/// <summary>Сигнал, який канал чату прийняв. Лише в пам'яті: містить токен каналу (A10).</summary>
internal sealed record class SentWakeSignal
{
    public required WakeSignal Signal { get; init; }
    public required DateTimeOffset SentAt { get; init; }
}
