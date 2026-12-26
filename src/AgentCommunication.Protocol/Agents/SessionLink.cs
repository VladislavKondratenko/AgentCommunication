namespace AgentCommunication.Protocol.Agents;

/// <summary>
/// Локальний канал, у який Claude Code приймає повідомлення для цього чату (X43). Токен діє, доки чат відкритий: його
/// не журналюють і тримають лише в пам'яті, а на час оновлення — у зашифрованому файлі, який нова версія одразу стирає
/// (A10, X55).
/// </summary>
public sealed record class SessionLink
{
    // Claude Code задає їх процесам чату: https://code.claude.com/docs/en/env-vars.
    public const string AddressVariable = "CLAUDE_CODE_MESSAGING_SOCKET";
    public const string TokenVariable = "CLAUDE_CODE_MESSAGING_TOKEN";

    public required string Address { get; init; }
    public required string Token { get; init; }

    public override string ToString()
    {
        return nameof(SessionLink);
    }
}
