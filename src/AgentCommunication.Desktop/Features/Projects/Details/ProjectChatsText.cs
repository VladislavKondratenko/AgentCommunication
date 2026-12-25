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
            { ReachableChatCount: > 0 } => Texts.ReachableChatsHint,
            { RecentChatCount: > 0 } => Texts.ReachableChatsBusy,
            _ => Texts.ReachableChatsNone,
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
