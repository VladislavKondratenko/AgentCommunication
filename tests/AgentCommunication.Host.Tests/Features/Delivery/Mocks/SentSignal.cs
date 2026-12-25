namespace AgentCommunication.Host.Tests.Features.Delivery.Mocks;

/// <summary>Сигнал, який отримав канал чату.</summary>
internal sealed record class SentSignal
{
    public required string Address { get; init; }
    public required string Text { get; init; }
}
