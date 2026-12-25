namespace AgentCommunication.Telegram.Gateway;

/// <summary>
/// Виклики бібліотеки з межею часу. Без неї запит, що чекає на розірваному з'єднанні, не завершується ніколи:
/// бібліотека не будить його навіть після звільнення клієнта.
/// </summary>
internal sealed class LibraryCallRunner : IDisposable
{
    private static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(60);
    private static readonly TimeSpan ExpiredCodePause = TimeSpan.FromSeconds(5);

    private readonly TimeProvider _timeProvider;
    private readonly CancellationTokenSource _lifetime = new();
    private readonly TaskCompletionSource _personAsked = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public LibraryCallRunner(TimeProvider timeProvider)
    {
        _timeProvider = timeProvider;
    }

    public ValueTask<TResult> RunAsync<TResult>(Func<Task<TResult>> call, CancellationToken cancellationToken) =>
        RunCoreAsync(token => call().WaitAsync(RequestTimeout, _timeProvider, token), cancellationToken);

    // Межа часу діє, доки людину ні про що не спитали; далі вхід чекає на неї скільки треба.
    public ValueTask<TResult> RunLoginAsync<TResult>(Func<Task<TResult>> call, CancellationToken cancellationToken) =>
        RunCoreAsync(token => WaitForLoginAsync(call, token), cancellationToken);

    // Людина побачила QR-код або запит коду: зв'язок є, тепер черга за нею.
    public void AcceptQuestion()
    {
        _personAsked.TrySetResult();
    }

    // З'єднання втрачено остаточно: вхід і запити бібліотека вже не завершить.
    // Чекати на скасування не можна: викликає це потік бібліотеки, якого чекає закриття клієнта.
    public void StopCalls()
    {
        _ = _lifetime.CancelAsync();
    }

    // Якщо годинник комп'ютера поспішає, код для бібліотеки застарілий одразу, і вона просила б нові без жодної паузи.
    public void WaitWhenExpired(DateTime expiresAt, CancellationToken cancellationToken)
    {
        if (expiresAt <= _timeProvider.GetUtcNow().UtcDateTime)
        {
            cancellationToken.WaitHandle.WaitOne(ExpiredCodePause);
        }
    }

    public void Dispose()
    {
        _lifetime.Cancel();
    }

    private async ValueTask<TResult> RunCoreAsync<TResult>(
        Func<CancellationToken, Task<TResult>> wait, CancellationToken cancellationToken)
    {
        using CancellationTokenSource linked =
            CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, _lifetime.Token);
        try
        {
            linked.Token.ThrowIfCancellationRequested();
            return await wait(linked.Token);
        }
        catch (Exception exception) when (cancellationToken.IsCancellationRequested is false)
        {
            throw LibraryFailureMapper.ConvertFailure(exception);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            throw new OperationCanceledException(cancellationToken);
        }
    }

    private async Task<TResult> WaitForLoginAsync<TResult>(Func<Task<TResult>> call, CancellationToken cancellationToken)
    {
        Task<TResult> login = call();
        Task firstStep = Task.WhenAny(login, _personAsked.Task);
        await firstStep.WaitAsync(RequestTimeout, _timeProvider, cancellationToken);
        return await login.WaitAsync(cancellationToken);
    }
}
