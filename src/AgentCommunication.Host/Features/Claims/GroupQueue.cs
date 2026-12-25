namespace AgentCommunication.Host.Features.Claims;

/// <summary>Дії однієї групи виконуються в порядку викликів, а різні групи одна одну не затримують.</summary>
internal sealed class GroupQueue
{
    private readonly Lock _lock = new();
    private readonly Dictionary<long, Task> _tails = [];

    public async ValueTask<TResult> RunAsync<TResult>(
        long groupId, Func<ValueTask<TResult>> action, CancellationToken cancellationToken)
    {
        TaskCompletionSource finished = new(TaskCreationOptions.RunContinuationsAsynchronously);
        Task previous = ReplaceTail(groupId, finished.Task);
        try
        {
            await previous.WaitAsync(cancellationToken);
            return await action();
        }
        finally
        {
            // Скасований у черзі не пропускає наступних поперед дії, що ще триває.
            _ = previous.ContinueWith(_ => finished.SetResult(), TaskScheduler.Default);
        }
    }

    public async ValueTask RunAsync(long groupId, Func<ValueTask> action, CancellationToken cancellationToken)
    {
        await RunAsync(groupId, RunActionAsync, cancellationToken);

        async ValueTask<bool> RunActionAsync()
        {
            await action();
            return true;
        }
    }

    private Task ReplaceTail(long groupId, Task tail)
    {
        lock (_lock)
        {
            Task previous = _tails.GetValueOrDefault(groupId, Task.CompletedTask);
            _tails[groupId] = tail;
            return previous;
        }
    }
}
