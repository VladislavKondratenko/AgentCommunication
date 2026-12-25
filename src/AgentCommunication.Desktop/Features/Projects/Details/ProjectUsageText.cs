using AgentCommunication.Desktop.Resources;

namespace AgentCommunication.Desktop.Features.Projects.Details;

internal static class ProjectUsageText
{
    public static string GetStateText(ProjectUsageState state)
    {
        return state switch
        {
            ProjectUsageState.Working => Texts.StateWorking,
            ProjectUsageState.NearLimit => Texts.StateNearLimit,
            ProjectUsageState.LimitReached => Texts.StateLimitReached,
            ProjectUsageState.Paused => Texts.StatePaused,
            _ => throw new ArgumentOutOfRangeException(nameof(state), state, "Невідомий стан проєкту."),
        };
    }

    public static string? FindNoteText(ProjectUsageState state)
    {
        return state switch
        {
            ProjectUsageState.NearLimit => Texts.NoteNearLimit,
            ProjectUsageState.LimitReached => Texts.NoteLimitReached,
            ProjectUsageState.Paused => Texts.NotePaused,
            _ => null,
        };
    }
}
