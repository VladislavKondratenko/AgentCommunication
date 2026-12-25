namespace AgentCommunication.Domain.Projects;

/// <summary>Пара «репозиторій — група» з лімітом і витратою за сьогодні.</summary>
public sealed record class ProjectSummary
{
    public required string RepositoryName { get; init; }
    public required string Folder { get; init; }
    public required long GroupId { get; init; }
    public required string GroupTitle { get; init; }
    public required int DailyLimit { get; init; }
    public required int ExtraToday { get; init; }
    public required int SentToday { get; init; }
    public required bool IsPaused { get; init; }
    public bool AreHooksInstalled { get; init; }

    /// <summary>Відкриті чати на цьому комп'ютері, які утиліта може розбудити (X43); чатів колег вона не бачить.</summary>
    public int ReachableChatCount { get; init; }

    /// <summary>Чати, яких утиліта не може розбудити, але які нещодавно зверталися до неї: імовірно, працюють.</summary>
    public int RecentChatCount { get; init; }

    /// <summary>Скільки хвилин тому звертався останній із них; без таких чатів — 0.</summary>
    public int MinutesSinceRecentChat { get; init; }
    public OrchestratorState Orchestrator { get; init; }
}
