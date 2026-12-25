namespace AgentCommunication.Desktop.Tests.Screens;

/// <summary>Екрани й стани, які тест відкриває і знімає.</summary>
public enum ScreenKind
{
    None = 0,
    Unavailable = 1,
    Connecting = 2,
    Key = 3,
    KeyHelp = 4,
    QrCode = 5,
    Phone = 6,
    Code = 7,
    Password = 8,
    PasswordError = 9,
    Failed = 10,
    Empty = 11,
    NewProject = 12,
    NewProjectGroups = 13,
    NewProjectBasicGroup = 14,
    Project = 15,
    ProjectNearLimit = 16,
    ProjectPaused = 17,
    GroupChange = 18,
    Account = 19,
    KeyReplacement = 20,
    GroupConversionError = 21,
    UpdateAvailable = 22,
    UpdateFailed = 23,
    ProjectOrchestrator = 24,
    ProjectOrchestratorClosed = 25,
}
