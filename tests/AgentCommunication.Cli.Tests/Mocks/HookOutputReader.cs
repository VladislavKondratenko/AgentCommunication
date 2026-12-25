using System.Text.Json;
using AgentCommunication.Cli.Features.Shared.Commands;
using Xunit;

namespace AgentCommunication.Cli.Tests.Mocks;

/// <summary>Читає stdout хука й перевіряє, що в ньому немає полів із рішеннями (X29).</summary>
internal static class HookOutputReader
{
    private static readonly string[] AllowedFields = ["hookEventName", "additionalContext"];

    public static string? ReadContext(CommandResult result, string expectedEvent)
    {
        using JsonDocument document = JsonDocument.Parse(result.Output);
        JsonProperty root = Assert.Single(document.RootElement.EnumerateObject());
        IEnumerable<string> fields = root.Value.EnumerateObject().Select(x => x.Name);
        string? eventName = root.Value.GetProperty("hookEventName").GetString();

        Assert.Equal("hookSpecificOutput", root.Name);
        Assert.Equal(AllowedFields, fields);
        Assert.Equal(expectedEvent, eventName);

        return root.Value.GetProperty("additionalContext").GetString();
    }
}
