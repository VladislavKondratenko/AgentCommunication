namespace AgentCommunication.Host.Features.Projects.Repositories;

/// <summary>Прочитане з .git/index.</summary>
internal sealed record class GitIndexContent
{
    public required IReadOnlyList<byte[]> Paths { get; init; }

    /// <summary>Є обов'язкове розширення (link, sdir): частина файлів у Paths не потрапила.</summary>
    public required bool IsPartial { get; init; }
}
