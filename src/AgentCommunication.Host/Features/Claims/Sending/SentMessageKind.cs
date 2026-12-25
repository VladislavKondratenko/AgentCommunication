namespace AgentCommunication.Host.Features.Claims.Sending;

/// <summary>Що саме надіслав чат.</summary>
internal enum SentMessageKind
{
    None = 0,
    Claim = 1,
    Reply = 2,
}
