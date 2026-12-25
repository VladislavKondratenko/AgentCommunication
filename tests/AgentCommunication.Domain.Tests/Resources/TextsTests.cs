using System.Collections;
using System.Globalization;
using System.Resources;
using System.Text.RegularExpressions;
using AgentCommunication.Domain.Resources;
using Xunit;

namespace AgentCommunication.Domain.Tests.Resources;

public sealed partial class TextsTests
{
    private const string UkrainianCulture = "uk";

    [Fact(DisplayName = "Англійські й українські тексти мають однакові ключі та підстановки")]
    public void Texts_WhenLanguagesAreCompared()
    {
        CultureInfo ukrainian = CultureInfo.GetCultureInfo(UkrainianCulture);

        SortedDictionary<string, string> englishPlaceholders = ReadPlaceholders(CultureInfo.InvariantCulture);
        SortedDictionary<string, string> ukrainianPlaceholders = ReadPlaceholders(ukrainian);

        Assert.NotEmpty(englishPlaceholders);
        Assert.Equal(englishPlaceholders, ukrainianPlaceholders);
    }

    [Theory(DisplayName = "Українська — для української мови, англійська — для будь-якої іншої")]
    [InlineData("uk-UA", "Зона заявки порожня.")]
    [InlineData("en-US", "The claim zone is empty.")]
    [InlineData("de-DE", "The claim zone is empty.")]
    public void ZoneEmpty_WhenLanguageVaries(string cultureName, string expected)
    {
        CultureInfo previous = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(cultureName);

        string text = Texts.ZoneEmpty;
        CultureInfo.CurrentUICulture = previous;

        Assert.Equal(expected, text);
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
