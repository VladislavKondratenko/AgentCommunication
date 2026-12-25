using System.Collections;
using System.Globalization;
using System.Reflection;
using System.Resources;
using System.Text.RegularExpressions;
using AgentCommunication.Host.Resources;
using Xunit;

namespace AgentCommunication.Host.Tests.Resources;

// partial вимагає генератор регулярних виразів (S1).
public sealed partial class TextsTests
{
    private const string Ukrainian = "uk";

    [Fact(DisplayName = "Обидві мови мають однакові ключі й підстановки, а кожен ключ — властивість у Texts")]
    public void Texts_WhenLanguagesCompared()
    {
        CultureInfo ukrainian = CultureInfo.GetCultureInfo(Ukrainian);
        PropertyInfo[] properties = typeof(Texts).GetProperties(BindingFlags.Public | BindingFlags.Static);
        string[] expectedKeys = [.. properties.Select(x => x.Name).Order(StringComparer.Ordinal)];

        SortedDictionary<string, string> englishPlaceholders = LoadPlaceholders(CultureInfo.InvariantCulture);
        SortedDictionary<string, string> ukrainianPlaceholders = LoadPlaceholders(ukrainian);

        Assert.NotEmpty(expectedKeys);
        Assert.Equal(expectedKeys, englishPlaceholders.Keys);
        Assert.Equal(englishPlaceholders, ukrainianPlaceholders);
    }

    [Theory(DisplayName = "Українська — для будь-якого її регіону, для решти мов — англійська")]
    [InlineData("uk-UA", "Проєкт")]
    [InlineData("en-US", "The project")]
    [InlineData("de-DE", "The project")]
    public void Format_WhenCultureChanges(string cultureName, string expectedStart)
    {
        const string repositoryName = "acme/budget";
        CultureInfo previous = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(cultureName);

        string text = Texts.Format(Texts.ProjectPaused, repositoryName);
        CultureInfo.CurrentUICulture = previous;

        Assert.StartsWith(expectedStart, text, StringComparison.Ordinal);
        Assert.Contains(repositoryName, text, StringComparison.Ordinal);
    }

    private static SortedDictionary<string, string> LoadPlaceholders(CultureInfo culture)
    {
        ResourceManager manager = new(typeof(Texts));
        ResourceSet? resources = manager.GetResourceSet(culture, createIfNotExists: true, tryParents: false);
        Assert.NotNull(resources);

        SortedDictionary<string, string> placeholders = new(StringComparer.Ordinal);
        foreach (DictionaryEntry entry in resources)
        {
            string key = Assert.IsType<string>(entry.Key);
            string text = Assert.IsType<string>(entry.Value);
            IEnumerable<string> found = MatchPlaceholder().Matches(text).Select(x => x.Value).Distinct();
            placeholders[key] = string.Join(',', found.Order(StringComparer.Ordinal));
        }

        return placeholders;
    }

    [GeneratedRegex(@"\{\d+\}", RegexOptions.CultureInvariant)]
    private static partial Regex MatchPlaceholder();
}
