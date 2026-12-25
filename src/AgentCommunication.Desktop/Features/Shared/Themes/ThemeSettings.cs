using System.Text.Json.Serialization;

namespace AgentCommunication.Desktop.Features.Shared.Themes;

/// <summary>Вміст файлу з вибором теми.</summary>
internal sealed record class ThemeSettings
{
    [JsonConverter(typeof(JsonStringEnumConverter<ThemeChoice>))]
    public required ThemeChoice Choice { get; init; }
}
