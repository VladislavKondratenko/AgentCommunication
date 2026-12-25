namespace AgentCommunication.Host.Features.Projects.Skills;

/// <summary>Звідки береться текст скіла, який утиліта ставить у репозиторії.</summary>
internal sealed class SkillOptions
{
    public string SourcePath { get; set; } = string.Empty;
}
