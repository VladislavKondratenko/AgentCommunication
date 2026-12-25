namespace AgentCommunication.Cli.Features.Hooks.Contract;

/// <summary>
/// Поля stdin хука Claude Code, які нам потрібні: https://code.claude.com/docs/en/hooks. Тексту запиту людини й вмісту
/// файлів тут немає навмисно: далі розбору JSON вони не йдуть (X28).
/// </summary>
internal sealed record class HookInput
{
    public required string SessionId { get; init; }
    public required string Cwd { get; init; }
    public string? AgentId { get; init; }
}
