namespace AgentCommunication.Protocol.Agents;

/// <summary>Відповісти на повідомлення в групі проєкту.</summary>
public sealed record class ReplyRequest
{
    public required AgentSession Session { get; init; }
    public required long MessageId { get; init; }
    public required string Text { get; init; }
    /// <summary>Заключне підтвердження домовленості: поза межею відповідей, але одне на тему (X60).</summary>
    public bool IsAgreement { get; init; }
    /// <summary>Запитання до власника, на яке він може відповісти реакцією 👍 чи 👎 (X63); для межі це звичайна відповідь.</summary>
    public bool IsQuestion { get; init; }
}
