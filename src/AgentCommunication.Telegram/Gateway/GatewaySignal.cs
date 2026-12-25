namespace AgentCommunication.Telegram.Gateway;

/// <summary>Сигнал зі з'єднання: готові події або вимога звірити групу.</summary>
internal sealed record class GatewaySignal
{
    public required GatewaySignalKind Kind { get; init; }
    public long GroupId { get; init; }
    public int Position { get; init; }
    public int PositionStep { get; init; }
    public IReadOnlyList<GroupEvent> Events { get; init; } = [];
}
