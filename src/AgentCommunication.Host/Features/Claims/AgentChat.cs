namespace AgentCommunication.Host.Features.Claims;

/// <summary>Чат Claude в межах проєкту: той самий чат в іншому проєкті — інший адресат (X23).</summary>
internal sealed record class AgentChat
{
    public required string SessionId { get; init; }
    public required long GroupId { get; init; }
}
