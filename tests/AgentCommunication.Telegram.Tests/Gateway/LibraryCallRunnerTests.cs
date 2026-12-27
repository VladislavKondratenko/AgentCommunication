using AgentCommunication.Domain.Messages;
using AgentCommunication.Telegram.Gateway;
using AgentCommunication.Telegram.Notices;
using AgentCommunication.Telegram.Tests.Mocks;
using WTelegram;
using Xunit;

namespace AgentCommunication.Telegram.Tests.Gateway;

public sealed class LibraryCallRunnerTests
{
    private const int Answer = 7;

    private static readonly TimeSpan RequestLimit = TimeSpan.FromSeconds(60);
    // Лише щоб зламаний код давав червоний тест, а не завислий.
    private static readonly TimeSpan WaitLimit = TimeSpan.FromSeconds(10);

    private readonly TaskCompletionSource<int> _call = new();
    private readonly InstantTimeProvider _instantTime = new();

    [Fact(DisplayName = "Запит без відповіді завершується за хвилину")]
    public async Task RunAsync_WhenTimeIsOver()
    {
        using LibraryCallRunner calls = new(_instantTime);

        ValueTask<int> request = calls.RunAsync(() => _call.Task, CancellationToken.None);

        await AssertUnavailableAsync(request);
        Assert.Equal([RequestLimit], _instantTime.Pauses);
    }

    [Fact(DisplayName = "Передача файла триває довше за хвилину, доки надходять нові частини, і обривається без них")]
    public async Task RunTransferAsync_WhenPartsComeSlowly()
    {
        const int slowParts = 5;
        TimeSpan partTime = RequestLimit * 0.75;
        ManualTimeProvider time = new();
        using LibraryCallRunner calls = new(time);
        Client.ProgressCallback? progress = null;
        ValueTask<int> transfer = calls.RunTransferAsync(StartTransfer, CancellationToken.None);

        for (int part = 0; part < slowParts; part++)
        {
            time.Advance(partTime);
            progress?.Invoke(part, slowParts);
        }

        bool wasFinished = transfer.IsCompleted;
        time.Advance(RequestLimit);

        Assert.False(wasFinished);
        await AssertUnavailableAsync(transfer);
        Assert.ThrowsAny<OperationCanceledException>(() => progress?.Invoke(slowParts, slowParts));

        Task<int> StartTransfer(Client.ProgressCallback callback)
        {
            progress = callback;
            return _call.Task;
        }
    }

    [Fact(DisplayName = "Відмова через розмір під час передачі не стає помилкою зв'язку")]
    public async Task RunTransferAsync_WhenContentIsTooLarge()
    {
        using LibraryCallRunner calls = new(TimeProvider.System);
        _call.SetException(AttachmentErrors.BuildTooLarge(AttachmentKind.Image));

        GatewayException exception = await Assert.ThrowsAsync<GatewayException>(
            () => calls.RunTransferAsync(_ => _call.Task, CancellationToken.None).AsTask());

        Assert.Equal(NoticeCode.ImageTooLarge, exception.Notice.Code);
    }

    [Fact(DisplayName = "Вхід, що не дійшов до QR-коду чи запиту коду, завершується за хвилину")]
    public async Task RunLoginAsync_WhenPersonIsNotAsked()
    {
        using LibraryCallRunner calls = new(_instantTime);

        ValueTask<int> login = calls.RunLoginAsync(() => _call.Task, CancellationToken.None);

        await AssertUnavailableAsync(login);
        Assert.Equal([RequestLimit], _instantTime.Pauses);
    }

    [Fact(DisplayName = "На дії людини вхід чекає без межі часу")]
    public async Task RunLoginAsync_WhenPersonIsAsked()
    {
        using LibraryCallRunner calls = new(_instantTime);
        calls.AcceptQuestion();

        ValueTask<int> login = calls.RunLoginAsync(() => _call.Task, CancellationToken.None);
        bool wasFinished = login.IsCompleted;
        _call.SetResult(Answer);
        int result = await login;

        Assert.False(wasFinished);
        Assert.Equal(Answer, result);
        Assert.Empty(_instantTime.Pauses);
    }

    [Fact(DisplayName = "Закриття з'єднання завершує і запит, і вхід, а нових запитів уже не надсилає")]
    public async Task Dispose_WhenCallsAreWaiting()
    {
        LibraryCallRunner calls = new(TimeProvider.System);
        ValueTask<int> request = calls.RunAsync(() => _call.Task, CancellationToken.None);
        ValueTask<int> login = calls.RunLoginAsync(() => _call.Task, CancellationToken.None);
        bool wasSentLate = false;

        calls.Dispose();
        ValueTask<int> late = calls.RunAsync(SendLate, CancellationToken.None);

        await AssertUnavailableAsync(request);
        await AssertUnavailableAsync(login);
        await AssertUnavailableAsync(late);
        Assert.False(wasSentLate);

        Task<int> SendLate()
        {
            wasSentLate = true;
            return _call.Task;
        }
    }

    [Fact(DisplayName = "Скасування тим, хто питав, — скасування, а не помилка зв'язку")]
    public async Task RunLoginAsync_WhenCancelled()
    {
        using LibraryCallRunner calls = new(TimeProvider.System);
        using CancellationTokenSource cancellation = new();
        Task<int> login = calls.RunLoginAsync(() => _call.Task, cancellation.Token).AsTask();

        await cancellation.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => login.WaitAsync(WaitLimit));
    }

    private static async Task AssertUnavailableAsync(ValueTask<int> call)
    {
        Task<int> limited = call.AsTask().WaitAsync(WaitLimit);
        GatewayException exception = await Assert.ThrowsAsync<GatewayException>(() => limited);
        Assert.Equal(GatewayFailure.Unavailable, exception.Failure);
    }
}
