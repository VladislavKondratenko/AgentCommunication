using System.Collections;
using System.Globalization;
using System.Resources;
using System.Text.RegularExpressions;
using AgentCommunication.Protocol.Resources;
using Xunit;

namespace AgentCommunication.Protocol.Tests.Resources;

public sealed partial class TextsTests
{
    [Fact(DisplayName = "Українські й англійські тексти мають однакові ключі та підстановки")]
    public void Resources_WhenLanguagesAreCompared()
    {
        CultureInfo ukrainian = CultureInfo.GetCultureInfo("uk");

        SortedDictionary<string, string> englishTexts = LoadPlaceholders(CultureInfo.InvariantCulture);
        SortedDictionary<string, string> ukrainianTexts = LoadPlaceholders(ukrainian);

        Assert.NotEmpty(englishTexts);
        Assert.Equal(englishTexts, ukrainianTexts);
    }

    [GeneratedRegex(@"\{\d+[^}]*\}")]
    private static partial Regex GetPlaceholderPattern();

    private static SortedDictionary<string, string> LoadPlaceholders(CultureInfo culture)
    {
        ResourceSet? texts = Texts.Resources.GetResourceSet(culture, createIfNotExists: true, tryParents: false);
        Assert.NotNull(texts);

        SortedDictionary<string, string> placeholders = new(StringComparer.Ordinal);
        foreach (DictionaryEntry entry in texts)
        {
            string name = Assert.IsType<string>(entry.Key);
            string text = Assert.IsType<string>(entry.Value);
            IEnumerable<string> found = GetPlaceholderPattern().Matches(text).Select(x => x.Value).Order();
            placeholders[name] = string.Join(' ', found);
        }

        return placeholders;
    }
}
