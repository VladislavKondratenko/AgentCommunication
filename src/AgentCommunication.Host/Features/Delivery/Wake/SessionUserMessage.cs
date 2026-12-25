namespace AgentCommunication.Host.Features.Delivery.Wake;

/// <summary>Вміст рядка <see cref="SessionUserLine"/>.</summary>
internal sealed record class SessionUserMessage
{
    private const string UserRole = "user";

    public string Role => UserRole;
    public required string Content { get; init; }
}
