namespace AgentCommunication.Protocol.Agents;

/// <summary>
/// Локальний канал, у який Claude Code приймає повідомлення для цього чату (X43). Токен діє, доки чат відкритий: його
/// тримають лише в пам'яті, не журналюють і не записують (A10).
/// </summary>
public sealed record class SessionLink
{
    public required string Address { get; init; }
    public required string Token { get; init; }

    public override string ToString()
    {
        return nameof(SessionLink);
    }
}
