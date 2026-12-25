using AgentCommunication.Host.Features.Projects.Repositories;

namespace AgentCommunication.Host.Features.Projects.Skills;

/// <summary>Перевірена, але ще не виконана зміна файла скіла; null замість тексту — файлу немає.</summary>
internal sealed record class SkillChange
{
    public required GitFolders Folders { get; init; }
    public string? PreviousText { get; init; }
    public string? NewText { get; init; }
}
