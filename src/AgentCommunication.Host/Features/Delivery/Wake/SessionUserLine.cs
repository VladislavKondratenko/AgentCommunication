namespace AgentCommunication.Host.Features.Delivery.Wake;

/// <summary>Другий рядок у каналі чату: повідомлення, яке чат отримає так, ніби його надіслала людина.</summary>
internal sealed record class SessionUserLine
{
    private const string UserType = "user";

    public string Type => UserType;
    public required SessionUserMessage Message { get; init; }
}
