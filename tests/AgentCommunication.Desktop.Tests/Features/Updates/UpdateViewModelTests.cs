using AgentCommunication.Desktop.Features.Updates;
using AgentCommunication.Desktop.Tests.Mocks;
using AgentCommunication.Domain.Errors;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Xunit;

namespace AgentCommunication.Desktop.Tests.Features.Updates;

public sealed class UpdateViewModelTests : IDisposable
{
    private const string NewVersion = "0.2.0-beta.1";
    private const string NewerVersion = "0.2.0-beta.2";

    private static readonly TimeSpan CheckInterval = TimeSpan.FromHours(1);

    private readonly DesktopFixture _desktop = new();
    private readonly CancellationTokenSource _closing = new();

    private UpdateViewModel Update => _desktop.Update;

    [Fact(DisplayName = "Новішої версії немає — плашки немає")]
    public async Task Watch_WhenVersionIsLatest()
    {
        SetFound(null);

        await WatchOnceAsync();

        Assert.False(Update.IsVisible);
    }

    [Theory(DisplayName = "Знайдене записано для чатів Claude Code, зокрема що нового немає; збій запису плашки не ховає")]
    [InlineData(NewVersion, false)]
    [InlineData(NewVersion, true)]
    [InlineData(null, false)]
    public async Task Watch_WhenChecked(string? version, bool isFailing)
    {
        ValueTask outcome = isFailing ? ValueTask.FromException(new IOException()) : ValueTask.CompletedTask;
        _desktop.VersionNews.SaveAsync(version, Arg.Any<CancellationToken>()).Returns(outcome);
        SetFound(version);

        await WatchOnceAsync();

        await _desktop.VersionNews.Received(1).SaveAsync(version, Arg.Any<CancellationToken>());
        bool isExpected = version is not null;
        Assert.Equal(isExpected, Update.IsVisible);
    }

    [Fact(DisplayName = "GitHub не відповів — плашки немає, програма працює далі")]
    public async Task Watch_WhenCheckFails()
    {
        HttpRequestException failure = new();
        _desktop.UpdateClient.FindNewVersionAsync(Arg.Any<CancellationToken>()).ThrowsAsync(failure);

        await WatchOnceAsync();

        Assert.False(Update.IsVisible);
    }

    [Fact(DisplayName = "Нова версія з'явилася, поки програма працює, — плашка показує її номер")]
    public async Task Watch_WhenVersionAppearsLater()
    {
        SetFound(null);
        Task watching = Update.WatchAsync(_closing.Token).AsTask();
        SetFound(NewVersion);

        _desktop.Time.Advance(CheckInterval);
        await WaitUntilVisibleAsync();
        await _closing.CancelAsync();
        await watching;

        Assert.Contains(NewVersion, Update.Title, StringComparison.Ordinal);
    }

    [Theory(DisplayName = "«Пізніше» ховає лише цю версію: ще новіша показується")]
    [InlineData(NewVersion, false)]
    [InlineData(NewerVersion, true)]
    public async Task Postpone_HidesOnlyThisVersion(string nextVersion, bool isVisible)
    {
        SetFound(NewVersion);
        await WatchOnceAsync();
        Update.PostponeCommand.Execute(null);
        SetFound(nextVersion);

        await WatchOnceAsync();

        Assert.Equal(isVisible, Update.IsVisible);
    }

    [Fact(DisplayName = "Оновлення: скачати, не дати підняти фоновий процес, зупинити його, замінити — саме в такому порядку")]
    public async Task Update_WhenConfirmed()
    {
        SetFound(NewVersion);
        await WatchOnceAsync();

        await Update.UpdateCommand.ExecuteAsync(CancellationToken.None);

        Received.InOrder(() =>
        {
            _desktop.UpdateClient.LoadUpdateAsync(Arg.Any<IProgress<int>>(), Arg.Any<CancellationToken>());
            _desktop.UpdateMark.Set();
            _desktop.HostControl.StopOutdatedAsync(NewVersion, Arg.Any<CancellationToken>());
            _desktop.UpdateClient.ApplyAndRestart();
        });
    }

    [Fact(DisplayName = "Фоновий процес завершився, не відповівши, — оновлення триває")]
    public async Task Update_WhenHostDoesNotAnswer()
    {
        DomainException failure = new(ErrorCode.DeliveryUnknown, "немає відповіді");
        SetFound(NewVersion);
        _desktop.HostControl.StopOutdatedAsync(NewVersion, Arg.Any<CancellationToken>()).Returns(ValueTask.FromException(failure));
        await WatchOnceAsync();

        await Update.UpdateCommand.ExecuteAsync(CancellationToken.None);

        _desktop.UpdateClient.Received(1).ApplyAndRestart();
        Assert.False(Update.IsFailed);
    }

    [Theory(DisplayName = "Старт вікна: позначку оновлення прибрано до першого звернення до процесу, навіть якщо не вдалося")]
    [InlineData(false)]
    [InlineData(true)]
    public async Task StopOutdated_WhenWindowStarts(bool isFailing)
    {
        if (isFailing)
        {
            _desktop.UpdateMark.When(x => x.Clear()).Throw<IOException>();
        }

        await _desktop.VersionKeeper.StopOutdatedAsync(NewVersion, CancellationToken.None);

        Received.InOrder(() =>
        {
            _desktop.UpdateMark.Clear();
            _desktop.HostControl.StopOutdatedAsync(NewVersion, Arg.Any<CancellationToken>());
        });
    }

    [Fact(DisplayName = "Скачати не вдалося — процес агентів не зупинено, плашка каже про збій і дає повторити")]
    public async Task Update_WhenDownloadFails()
    {
        HttpRequestException failure = new();
        SetFound(NewVersion);
        _desktop.UpdateClient
            .LoadUpdateAsync(Arg.Any<IProgress<int>>(), Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromException(failure));
        await WatchOnceAsync();

        await Update.UpdateCommand.ExecuteAsync(CancellationToken.None);

        await _desktop.HostControl.DidNotReceiveWithAnyArgs().StopOutdatedAsync(string.Empty, CancellationToken.None);
        _desktop.UpdateClient.DidNotReceive().ApplyAndRestart();
        Assert.True(Update.IsFailed);
        Assert.True(Update.IsVisible);
        Assert.False(Update.IsUpdating);
    }

    [Fact(DisplayName = "Після збою з'явилася ще новіша версія — плашка не згадує про старий збій")]
    public async Task Watch_WhenNewerVersionFollowsFailure()
    {
        HttpRequestException failure = new();
        SetFound(NewVersion);
        _desktop.UpdateClient
            .LoadUpdateAsync(Arg.Any<IProgress<int>>(), Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromException(failure));
        await WatchOnceAsync();
        await Update.UpdateCommand.ExecuteAsync(CancellationToken.None);
        SetFound(NewerVersion);

        await WatchOnceAsync();

        Assert.False(Update.IsFailed);
    }

    public void Dispose()
    {
        _closing.Dispose();
        _desktop.Dispose();
    }

    private void SetFound(string? version)
    {
        _desktop.UpdateClient.FindNewVersionAsync(Arg.Any<CancellationToken>()).Returns(version);
    }

    private async Task WatchOnceAsync()
    {
        using CancellationTokenSource closing = new();
        Task watching = Update.WatchAsync(closing.Token).AsTask();
        await closing.CancelAsync();
        await watching;
    }

    private async Task WaitUntilVisibleAsync()
    {
        using CancellationTokenSource patience = new(TimeSpan.FromSeconds(10));
        while (Update.IsVisible is false)
        {
            await Task.Delay(TimeSpan.FromMilliseconds(10), patience.Token);
        }
    }
}
