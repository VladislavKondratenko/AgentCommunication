using AgentCommunication.Desktop.Resources;
using AgentCommunication.Domain.Projects;

namespace AgentCommunication.Desktop.Features.Projects.Details;

/// <summary>Чи побачить хтось нову задачу: чати, які можна розбудити (X43), і чати, що нещодавно працювали.</summary>
internal static class ProjectChatsText
{
    public static string GetHint(ProjectSummary project)
    {
        return project switch
        {
            { Orchestrator: OrchestratorState.Reachable } => Texts.ReachableChatsOrchestrator,
            { Orchestrator: OrchestratorState.Unreachable } => Texts.ReachableChatsWaiting,
            { ReachableChatCount: > 0 } => Texts.ReachableChatsHint,
            { RecentChatCount: > 0 } => Texts.ReachableChatsBusy,
            _ => Texts.ReachableChatsNone,
        };
    }

    public static string GetOrchestratorText(OrchestratorState state)
    {
        return state switch
        {
            OrchestratorState.Reachable => Texts.OrchestratorReachable,
            OrchestratorState.Unreachable => Texts.OrchestratorUnreachable,
            _ => Texts.OrchestratorNone,
        };
    }

    // Задача чекає лише на оркестратора: інші чати на зв'язку її не побачать (X44).
    public static bool IsTaskUnseen(ProjectSummary project)
    {
        return project switch
        {
            { Orchestrator: OrchestratorState.Reachable } => false,
            { Orchestrator: OrchestratorState.Unreachable } => true,
            _ => project is { ReachableChatCount: 0, RecentChatCount: 0 },
        };
    }

    public static string? FindRecentText(ProjectSummary project)
    {
        return project switch
        {
            { RecentChatCount: 0 } => null,
            { MinutesSinceRecentChat: 0 } => Texts.FormatRecentChatsNow(project.RecentChatCount),
            _ => Texts.FormatRecentChats(project.RecentChatCount, project.MinutesSinceRecentChat),
        };
    }
}
