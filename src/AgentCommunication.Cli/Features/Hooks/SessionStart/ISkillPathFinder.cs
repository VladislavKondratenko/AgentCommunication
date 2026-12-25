namespace AgentCommunication.Cli.Features.Hooks.SessionStart;

/// <summary>Файл скіла поруч із програмою: у worktree скіла немає, бо в git він не потрапляє (X32).</summary>
internal interface ISkillPathFinder
{
    /// <summary>Повний шлях для агента; null — файлу поруч немає.</summary>
    public string? FindPath();
}
