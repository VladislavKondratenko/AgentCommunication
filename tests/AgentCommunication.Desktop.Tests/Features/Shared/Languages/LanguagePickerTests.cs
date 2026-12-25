using System.Globalization;
using AgentCommunication.Desktop.Features.Login.ApiKeys;
using AgentCommunication.Desktop.Features.Shell;
using AgentCommunication.Desktop.Tests.Mocks;
using AgentCommunication.Domain.Connection;
using AgentCommunication.Protocol.Languages;
using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.VisualTree;
using NSubstitute;
using Xunit;

namespace AgentCommunication.Desktop.Tests.Features.Shared.Languages;

public sealed class LanguagePickerTests
{
    [Fact(DisplayName = "Мова міняється одразу: нові тексти, введене лишається, фокус — на виборі мови")]
    public async Task Select_ReopensTexts()
    {
        const string ukrainianTitle = "Ключ Telegram";
        const string englishTitle = "Telegram key";
        await HeadlessApp.RunAsync(async () =>
        {
            using DesktopFixture desktop = new();
            await desktop.OpenAsync(ConnectionState.NoKey);
            KeyStepViewModel step = desktop.GetStep<KeyStepViewModel>();
            step.ApiId = Samples.ApiId;
            MainWindow window = new() { DataContext = desktop.Shell };
            window.Show();
            IReadOnlyList<string?> before = ListTexts(window);

            step.LanguagePicker.SelectedOption = step.LanguagePicker.Options.Single(x => x.Choice == LanguageChoice.English);
            IReadOnlyList<string?> after = ListTexts(window);

            object? focused = window.FocusManager?.GetFocusedElement();
            Assert.Contains(ukrainianTitle, before);
            Assert.Contains(englishTitle, after);
            Assert.DoesNotContain(ukrainianTitle, after);
            Assert.Equal(LanguageChoice.English, desktop.Language.Choice);
            Assert.Equal(Samples.ApiId, step.ApiId);
            Assert.IsType<ComboBox>(focused);
            window.Close();
        });
    }

    [Fact(DisplayName = "Опитування, що вже триває, після зміни мови питає процес новою мовою")]
    public async Task Select_ChangesLanguageOfRunningPoll()
    {
        const string expected = "en";
        await HeadlessApp.RunAsync(async () =>
        {
            using DesktopFixture desktop = new();
            using CancellationTokenSource closing = new();
            List<string> askedLanguages = [];
            desktop.Host.GetConnectionAsync(Arg.Any<CancellationToken>()).Returns(_ => RecordQuestion(askedLanguages));
            ValueTask watching = desktop.Monitor.WatchAsync(closing.Token);

            await desktop.Languages.SelectAsync(LanguageChoice.English, CancellationToken.None);
            TaskCompletionSource polled = new();
            desktop.Monitor.Refreshed += (_, _) => polled.TrySetResult();
            desktop.Time.Advance(TimeSpan.FromSeconds(1));
            await polled.Task;
            await closing.CancelAsync();
            await watching;

            Assert.Equal(expected, askedLanguages[^1]);
        });
    }

    private static ConnectionStatus RecordQuestion(List<string> askedLanguages)
    {
        askedLanguages.Add(CultureInfo.CurrentUICulture.Name);
        return Samples.BuildStatus(ConnectionState.Connected);
    }

    private static IReadOnlyList<string?> ListTexts(Window window)
    {
        Dispatcher.UIThread.RunJobs();
        return [.. window.GetVisualDescendants().OfType<TextBlock>().Select(block => block.Text)];
    }
}
