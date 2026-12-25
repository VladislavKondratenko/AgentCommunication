using AgentCommunication.Host.Features.Delivery.Inbox;

namespace AgentCommunication.Host.Features.Delivery.Wake;

/// <summary>Один сигнал чатові про все важливе, чого він ще не прочитав.</summary>
internal sealed record class WakeSignal
{
    public required ReachableChat Recipient { get; init; }
    public required IReadOnlyList<long> MessageIds { get; init; }

    /// <summary>Скільки разів чат читав скриньку до цього сигналу: нове читання означає, що сигнал спрацював.</summary>
    public required int ReadingCount { get; init; }

    /// <summary>Повтор про листи, про які чатові вже сигналили, а він їх не прочитав.</summary>
    public required bool IsReminder { get; init; }

    /// <summary>
    /// Котрий це поспіль сигнал у цей канал із тими самими повідомленнями, після першого. Без цього числа тексти були б
    /// однакові, а однакові поспіль Claude Code відкидає.
    /// </summary>
    public required int RepeatNumber { get; init; }
}
