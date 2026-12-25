using System.Collections;
using System.Globalization;
using System.Resources;
using System.Text.RegularExpressions;
using AgentCommunication.Desktop.Resources;
using Xunit;

namespace AgentCommunication.Desktop.Tests.Resources;

public sealed partial class TextsTests
{
    private const string UkrainianCode = "uk";

    private static readonly ResourceManager Manager = new(typeof(Texts));

    [Fact(DisplayName = "Українські й англійські тексти мають однакові ключі та підстановки")]
    public void Resources_HaveSameKeysAndPlaceholders()
    {
        SortedDictionary<string, string> english = LoadPlaceholders(CultureInfo.InvariantCulture);

        SortedDictionary<string, string> ukrainian = LoadPlaceholders(new(UkrainianCode));

        Assert.NotEmpty(english);
        Assert.Equal(english, ukrainian);
    }

    private static SortedDictionary<string, string> LoadPlaceholders(CultureInfo culture)
    {
        ResourceSet resources = Manager.GetResourceSet(culture, createIfNotExists: true, tryParents: false)
            ?? throw new MissingManifestResourceException(culture.Name);
        SortedDictionary<string, string> placeholdersByKey = new(StringComparer.Ordinal);
        foreach (DictionaryEntry entry in resources)
        {
            string text = entry.Value?.ToString() ?? string.Empty;
            IEnumerable<string> placeholders = MatchPlaceholder().Matches(text).Select(match => match.Value).Order();
            placeholdersByKey[entry.Key.ToString() ?? string.Empty] = string.Join(',', placeholders);
        }

        return placeholdersByKey;
    }

    [GeneratedRegex(@"\{\d+\}")]
    private static partial Regex MatchPlaceholder();
}
