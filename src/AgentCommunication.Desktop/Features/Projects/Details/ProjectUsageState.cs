namespace AgentCommunication.Desktop.Features.Projects.Details;

/// <summary>Чи можуть агенти проєкту зараз писати в групу.</summary>
internal enum ProjectUsageState
{
    None = 0,
    Working = 1,
    NearLimit = 2,
    LimitReached = 3,
    Paused = 4,
}
