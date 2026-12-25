using AgentCommunication.Desktop.Features.Shell.Instances;
using Xunit;

namespace AgentCommunication.Desktop.Tests.Features.Shell.Instances;

public sealed class WindowInstanceTests : IDisposable
{
    private static readonly TimeSpan ShortTimeout = TimeSpan.FromMilliseconds(400);

    private readonly string _folder = Directory.CreateTempSubdirectory("agentcomm-window-").FullName;

    [Fact(DisplayName = "Кожен наступний запуск показує перше вікно й завершується")]
    public async Task TryStart_WhenRunning_OpensFirstWindow()
    {
        const int laterStarts = 3;
        int openCount = 0;
        using CancellationTokenSource closing = new();
        using WindowInstance first = BuildInstance(_folder);
        first.OpenRequested += (_, _) => openCount++;
        bool isFirstStarted = await first.TryStartAsync(CancellationToken.None);
        Task watching = first.WatchAsync(closing.Token).AsTask();

        List<bool> laterResults = [];
        for (int start = 0; start < laterStarts; start++)
        {
            using WindowInstance later = BuildInstance(_folder);
            bool isStarted = await later.TryStartAsync(CancellationToken.None);
            laterResults.Add(isStarted);
        }

        await closing.CancelAsync();
        await watching;

        Assert.True(isFirstStarted);
        Assert.All(laterResults, Assert.False);
        Assert.Equal(laterStarts, openCount);
    }

    [Fact(DisplayName = "Після виходу першого вікна наступний запуск відкриває своє")]
    public async Task TryStart_WhenFirstExited_Starts()
    {
        WindowInstance first = BuildInstance(_folder);
        await first.TryStartAsync(CancellationToken.None);
        first.Dispose();
        using WindowInstance second = BuildInstance(_folder);

        bool isStarted = await second.TryStartAsync(CancellationToken.None);

        Assert.True(isStarted);
    }

    [Fact(DisplayName = "Перше вікно зависло й не відповідає: другий запуск усе одно відкриває вікно")]
    public async Task TryStart_WhenFirstIsSilent_Starts()
    {
        using WindowInstance first = BuildInstance(_folder);
        await first.TryStartAsync(CancellationToken.None);
        WindowInstanceOptions options = WindowInstanceOptionsBuilder.Build(_folder) with { StartTimeout = ShortTimeout };
        using WindowInstance second = new(options);

        bool isStarted = await second.TryStartAsync(CancellationToken.None);

        Assert.True(isStarted);
    }

    [Fact(DisplayName = "Інша тека даних — інше вікно")]
    public async Task TryStart_WhenFolderDiffers_Starts()
    {
        string otherFolder = Path.Combine(_folder, "other");
        using WindowInstance first = BuildInstance(_folder);
        await first.TryStartAsync(CancellationToken.None);
        using WindowInstance second = BuildInstance(otherFolder);

        bool isStarted = await second.TryStartAsync(CancellationToken.None);

        Assert.True(isStarted);
    }

    public void Dispose() => Directory.Delete(_folder, true);

    private static WindowInstance BuildInstance(string folder)
    {
        WindowInstanceOptions options = WindowInstanceOptionsBuilder.Build(folder);
        return new(options);
    }
}
