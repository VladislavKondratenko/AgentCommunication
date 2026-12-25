using AgentCommunication.Desktop.Features.Shared.Themes;
using Xunit;

namespace AgentCommunication.Desktop.Tests.Features.Shared.Themes;

public sealed class ThemePreferenceTests : IDisposable
{
    private const string FileName = "theme.json";

    private readonly string _folder = Directory.CreateTempSubdirectory("agentcomm-test-").FullName;

    [Fact(DisplayName = "Без вибору — тема системи, і файл від читання не з'являється")]
    public void Choice_WhenNothingIsChosen()
    {
        ThemePreference preference = BuildPreference();

        ThemeChoice choice = preference.Choice;

        Assert.Equal(ThemeChoice.System, choice);
        Assert.Empty(Directory.GetFiles(_folder));
    }

    [Theory(DisplayName = "Вибір переживає перезапуск, а поруч не лишається тимчасових файлів")]
    [InlineData((int)ThemeChoice.System)]
    [InlineData((int)ThemeChoice.Light)]
    [InlineData((int)ThemeChoice.Dark)]
    public async Task UpdateAsync_WhenRestarted(int choice)
    {
        ThemeChoice expected = (ThemeChoice)choice;
        ThemePreference preference = BuildPreference();

        await preference.UpdateAsync(ThemeChoice.Dark, CancellationToken.None);
        await preference.UpdateAsync(expected, CancellationToken.None);
        ThemePreference restarted = BuildPreference();

        string file = Assert.Single(Directory.GetFiles(_folder));
        Assert.Equal(FileName, Path.GetFileName(file));
        Assert.Equal(expected, restarted.Choice);
    }

    [Theory(DisplayName = "Пошкоджений файл вибору не заважає відкрити вікно: діє тема системи")]
    [InlineData("не json")]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("{}")]
    [InlineData("""{"Choice":"Purple"}""")]
    [InlineData("""{"Choice":"None"}""")]
    [InlineData("""{"Choice":7}""")]
    public async Task Choice_WhenFileIsCorrupt(string content)
    {
        string file = Path.Combine(_folder, FileName);
        await File.WriteAllTextAsync(file, content);
        ThemePreference preference = BuildPreference();

        ThemeChoice choice = preference.Choice;

        Assert.Equal(ThemeChoice.System, choice);
    }

    [Fact(DisplayName = "None — не вибір")]
    public async Task UpdateAsync_WhenChoiceIsNone()
    {
        ThemePreference preference = BuildPreference();

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            async () => await preference.UpdateAsync(ThemeChoice.None, CancellationToken.None));

        Assert.Empty(Directory.GetFiles(_folder));
    }

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private ThemePreference BuildPreference()
    {
        ThemePreferenceOptions options = new() { DataFolder = _folder };
        return new(options);
    }
}
