using AgentCommunication.Desktop.Features.Shared.Hosting;
using AgentCommunication.Desktop.Tests.Mocks;
using NSubstitute;
using Xunit;

namespace AgentCommunication.Desktop.Tests.Features.Shared.Hosting;

public sealed class HostMonitorTests : IDisposable
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(1);

    private readonly DesktopFixture _desktop = new();

    [Fact(DisplayName = "Опитує одразу й далі щосекунди, після закриття вікна зупиняється")]
    public async Task Watch_PollsEverySecond()
    {
        const int expectedPolls = 3;
        using CancellationTokenSource closing = new();

        Task watching = _desktop.Monitor.WatchAsync(closing.Token).AsTask();
        await AdvanceToPollAsync(2);
        await AdvanceToPollAsync(expectedPolls);
        await closing.CancelAsync();
        await watching;

        await _desktop.Host.Received(expectedPolls).GetConnectionAsync(Arg.Any<CancellationToken>());
    }

    [Fact(DisplayName = "Сховане вікно опитує процес раз на десять секунд, а не щосекунди")]
    public async Task Watch_WhenInTray_PollsRarely()
    {
        const int firstPoll = 1;
        TimeSpan almostTrayInterval = TimeSpan.FromSeconds(9);
        using CancellationTokenSource closing = new();
        Task watching = _desktop.Monitor.WatchAsync(closing.Token).AsTask();
        _desktop.Monitor.Pace = PollPace.Tray;

        _desktop.Time.Advance(almostTrayInterval);
        await _desktop.Host.Received(firstPoll).GetConnectionAsync(Arg.Any<CancellationToken>());
        await AdvanceToPollAsync(firstPoll + 1);
        await closing.CancelAsync();
        await watching;

        Assert.Equal(PollPace.Tray, _desktop.Monitor.Pace);
    }

    public void Dispose() => _desktop.Dispose();

    // Таймер відпускає очікування в іншому потоці: тест чекає самого опитування, а не певного часу.
    private async ValueTask AdvanceToPollAsync(int pollNumber)
    {
        TaskCompletionSource polled = new(TaskCreationOptions.RunContinuationsAsynchronously);
        _desktop.Monitor.Refreshed += (_, _) => polled.TrySetResult();
        _desktop.Time.Advance(PollInterval);
        await polled.Task;
        await _desktop.Host.Received(pollNumber).GetConnectionAsync(Arg.Any<CancellationToken>());
    }
}
