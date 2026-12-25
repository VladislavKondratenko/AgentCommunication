namespace AgentCommunication.Protocol.Agents;

/// <summary>Чат Claude Code: за текою визначається проєкт, за ідентифікатором — адресат повідомлень (X23).</summary>
public sealed record class AgentSession
{
    public required string SessionId { get; init; }
    public required string Folder { get; init; }
    /// <summary>Немає — чат отримує повідомлення лише під час роботи: старий Claude Code або вимкнений обмін між чатами.</summary>
    public SessionLink? Link { get; init; }
}
