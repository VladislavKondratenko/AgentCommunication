using System.Collections;
using System.Globalization;
using System.Resources;
using System.Text.RegularExpressions;
using AgentCommunication.Cli.Resources;
using AgentCommunication.Cli.Tests.Mocks;
using Xunit;

namespace AgentCommunication.Cli.Tests.Resources;

public sealed partial class TextsTests
{
    [Fact(DisplayName = "Англійські й українські тексти мають однакові ключі та підстановки")]
    public void Texts_WhenLanguagesAreCompared()
    {
        CultureInfo ukrainian = CultureInfo.GetCultureInfo(CliFixture.Ukrainian);

        SortedDictionary<string, string> englishPlaceholders = ReadPlaceholders(CultureInfo.InvariantCulture);
        SortedDictionary<string, string> ukrainianPlaceholders = ReadPlaceholders(ukrainian);

        Assert.NotEmpty(englishPlaceholders);
        Assert.Equal(englishPlaceholders, ukrainianPlaceholders);
    }

    [GeneratedRegex(@"\{\d+[^}]*\}")]
    private static partial Regex MatchPlaceholder();

    private static SortedDictionary<string, string> ReadPlaceholders(CultureInfo culture)
    {
        ResourceManager manager = new(typeof(Texts));
        ResourceSet? resources = manager.GetResourceSet(culture, createIfNotExists: true, tryParents: false);
        Assert.NotNull(resources);

        SortedDictionary<string, string> placeholders = new(StringComparer.Ordinal);
        foreach (DictionaryEntry entry in resources)
        {
            string text = $"{entry.Value}";
            IEnumerable<string> found = MatchPlaceholder().Matches(text).Select(x => x.Value).Order(StringComparer.Ordinal);
            placeholders[$"{entry.Key}"] = string.Join(' ', found);
        }

        return placeholders;
    }
}
