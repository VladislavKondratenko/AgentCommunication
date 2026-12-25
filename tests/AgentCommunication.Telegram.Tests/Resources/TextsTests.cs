using System.Collections;
using System.Globalization;
using System.Reflection;
using System.Resources;
using System.Text.RegularExpressions;
using AgentCommunication.Telegram.Notices;
using AgentCommunication.Telegram.Resources;
using Xunit;

namespace AgentCommunication.Telegram.Tests.Resources;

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

    [Fact(DisplayName = "Кожна причина має свій текст")]
    public void BuildText_WhenCodeIsKnown()
    {
        IEnumerable<NoticeCode> codes = Enum.GetValues<NoticeCode>().Where(x => x != NoticeCode.None);
        string[] names = [.. codes.Select(x => x.ToString())];
        SortedDictionary<string, string> texts = LoadPlaceholders(CultureInfo.InvariantCulture);

        string?[] built = [.. codes.Select(BuildNoticeText)];

        int distinctCount = built.Distinct().Count();
        Assert.Subset(texts.Keys.ToHashSet(), names.ToHashSet());
        Assert.Equal(names.Length, distinctCount);
    }

    private static string? BuildNoticeText(NoticeCode code)
    {
        Notice notice = new() { Code = code };
        return NoticeTextBuilder.BuildText(notice);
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
