namespace AgentCommunication.Host.Features.Delivery.Inbox;

/// <summary>Останнє оброблене повідомлення групи.</summary>
internal sealed record class HandledPosition
{
    public required long GroupId { get; init; }
    public required long LastMessageId { get; init; }
}
