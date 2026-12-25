namespace AgentCommunication.Host.Features.Projects.Hooks;

/// <summary>Бажаний стан хуків у репозиторії.</summary>
internal sealed record class HookChange
{
    public required string Folder { get; init; }
    public required bool ShouldInstall { get; init; }
}
