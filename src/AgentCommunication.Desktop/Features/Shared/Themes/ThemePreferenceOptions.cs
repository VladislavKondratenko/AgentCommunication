namespace AgentCommunication.Desktop.Features.Shared.Themes;

/// <summary>Де лежить вибір теми.</summary>
internal sealed record class ThemePreferenceOptions
{
    public required string DataFolder { get; init; }
}
