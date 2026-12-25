using AgentCommunication.Domain.Errors;

namespace AgentCommunication.Protocol.Channel;

/// <summary>Помилка, з якої клієнт відновлює DomainException.</summary>
internal sealed record class ChannelError
{
    public required ErrorCode Code { get; init; }
    public required string Message { get; init; }
}
