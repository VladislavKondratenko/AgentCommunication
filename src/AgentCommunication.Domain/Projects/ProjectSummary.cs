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

    /// <summary>Чати на цьому комп'ютері, які зараз чекають повідомлень із групи; слухачів колег утиліта не бачить.</summary>
    public int ListenerCount { get; init; }

    /// <summary>Чати, які зараз не слухають, але нещодавно зверталися до утиліти: імовірно, працюють.</summary>
    public int RecentChatCount { get; init; }

    /// <summary>Скільки хвилин тому звертався останній із них; без таких чатів — 0.</summary>
    public int MinutesSinceRecentChat { get; init; }
}
