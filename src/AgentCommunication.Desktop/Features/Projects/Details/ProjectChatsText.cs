using AgentCommunication.Desktop.Resources;
using AgentCommunication.Domain.Projects;

namespace AgentCommunication.Desktop.Features.Projects.Details;

/// <summary>Чи почує хтось нову задачу: чати, що слухають, і чати, що нещодавно працювали (X38).</summary>
internal static class ProjectChatsText
{
    public static string GetHint(ProjectSummary project)
    {
        return project switch
        {
            { ListenerCount: > 0 } => Texts.ListenersHint,
            { RecentChatCount: > 0 } => Texts.ListenersBusy,
            _ => Texts.ListenersNone,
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
