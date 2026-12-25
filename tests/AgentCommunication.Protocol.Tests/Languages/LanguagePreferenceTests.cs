using System.Globalization;
using AgentCommunication.Domain.Errors;
using AgentCommunication.Protocol.Channel;
using AgentCommunication.Protocol.Languages;
using Xunit;

namespace AgentCommunication.Protocol.Tests.Languages;

public sealed class LanguagePreferenceTests : IDisposable
{
    private const string Ukrainian = "uk";
    private const string English = "en";

    private readonly CultureInfo _originalCulture = CultureInfo.CurrentUICulture;
    private readonly string _folder = Directory.CreateTempSubdirectory("agentcomm-test-").FullName;

    [Theory(DisplayName = "Без вибору — мова системи: українська, а для будь-якої іншої англійська")]
    [InlineData("uk-UA", Ukrainian)]
    [InlineData("uk", Ukrainian)]
    [InlineData("en-US", English)]
    [InlineData("pl-PL", English)]
    [InlineData("ru-RU", English)]
    [InlineData("", English)]
    public void Culture_WhenNothingIsChosen(string systemLanguage, string expected)
    {
        LanguagePreference preference = BuildPreference(systemLanguage);

        Assert.Equal(LanguageChoice.System, preference.Choice);
        Assert.Equal(expected, preference.Culture.Name);
    }

    [Theory(DisplayName = "Вибір людини сильніший за мову системи й переживає перезапуск")]
    [InlineData("en-US", LanguageChoice.Ukrainian, Ukrainian)]
    [InlineData("uk-UA", LanguageChoice.English, English)]
    public async Task UpdateAsync_WhenRestarted(string systemLanguage, LanguageChoice choice, string expected)
    {
        LanguagePreference preference = BuildPreference(systemLanguage);

        await preference.UpdateAsync(choice, CancellationToken.None);
        LanguagePreference restarted = BuildPreference(systemLanguage);

        Assert.Equal(choice, restarted.Choice);
        Assert.Equal(expected, restarted.Culture.Name);
    }

    [Fact(DisplayName = "Повернення до мови системи не плутає її з мовою, яку програма вже поставила собі")]
    public async Task UpdateAsync_WhenSystemIsChosenAgain()
    {
        LanguagePreference preference = BuildPreference("en-US");
        await preference.UpdateAsync(LanguageChoice.Ukrainian, CancellationToken.None);
        CultureInfo.CurrentUICulture = preference.Culture;

        await preference.UpdateAsync(LanguageChoice.System, CancellationToken.None);

        Assert.Equal(English, preference.Culture.Name);
    }

    [Fact(DisplayName = "Вибір, зроблений в іншому процесі, видно без перезапуску")]
    public async Task Choice_WhenChangedElsewhere()
    {
        LanguagePreference window = BuildPreference("en-US");
        LanguagePreference host = BuildPreference("en-US");

        await window.UpdateAsync(LanguageChoice.Ukrainian, CancellationToken.None);

        Assert.Equal(LanguageChoice.Ukrainian, host.Choice);
    }

    [Theory(DisplayName = "Пошкоджений файл вибору не зупиняє утиліту: діє мова системи")]
    [InlineData("не json")]
    [InlineData("null")]
    [InlineData("""{"Choice":"Klingon"}""")]
    [InlineData("""{"Choice":"None"}""")]
    public async Task Choice_WhenFileIsCorrupt(string content)
    {
        LanguagePreference preference = BuildPreference("uk-UA");
        await preference.UpdateAsync(LanguageChoice.English, CancellationToken.None);
        string file = Assert.Single(Directory.GetFiles(_folder));
        await File.WriteAllTextAsync(file, content);

        Assert.Equal(LanguageChoice.System, preference.Choice);
        Assert.Equal(Ukrainian, preference.Culture.Name);
    }

    [Fact(DisplayName = "None — не вибір")]
    public async Task UpdateAsync_WhenChoiceIsNone()
    {
        LanguagePreference preference = BuildPreference("en-US");

        DomainException exception = await Assert.ThrowsAsync<DomainException>(
            async () => await preference.UpdateAsync(LanguageChoice.None, CancellationToken.None));

        Assert.Equal(ErrorCode.InvalidInput, exception.Code);
    }

    public void Dispose()
    {
        CultureInfo.CurrentUICulture = _originalCulture;
        Directory.Delete(_folder, recursive: true);
    }

    private LanguagePreference BuildPreference(string systemLanguage)
    {
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(systemLanguage);
        ChannelOptions options = ChannelOptionsBuilder.Build(_folder, hostPath: null);

        return new LanguagePreference(options);
    }
}
