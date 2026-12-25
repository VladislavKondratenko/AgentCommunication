namespace AgentCommunication.Host.Features.Projects.Storage;

/// <summary>Збережена пара «репозиторій — група». Usage — остання доба, коли щось надсилали або додавали.</summary>
internal sealed record class ProjectSettings
{
    public required string RepositoryName { get; init; }
    public required string Folder { get; init; }
    public required long GroupId { get; init; }
    public required string GroupTitle { get; init; }
    public required int DailyLimit { get; init; }
    public required bool IsPaused { get; init; }
    public DailyUsage? Usage { get; init; }
}
