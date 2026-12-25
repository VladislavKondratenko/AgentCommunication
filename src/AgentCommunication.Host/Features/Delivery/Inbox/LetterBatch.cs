namespace AgentCommunication.Host.Features.Delivery.Inbox;

/// <summary>Повідомлення групи й листи, що з них виходять.</summary>
internal sealed record class LetterBatch
{
    public required MessageBatch Source { get; init; }
    public required IReadOnlyList<Letter> Letters { get; init; }
}
