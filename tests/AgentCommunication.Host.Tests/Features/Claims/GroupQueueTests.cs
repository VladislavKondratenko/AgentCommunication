using AgentCommunication.Host.Features.Claims;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Claims;

public sealed class GroupQueueTests
{
    private const long GroupId = 1;
    private const long OtherGroupId = 2;

    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    private readonly GroupQueue _queue = new();
    private readonly List<string> _steps = [];
    private readonly CancellationToken _token = CancellationToken.None;

    [Fact(DisplayName = "Скасований у черзі не пропускає наступного поперед дії, що триває, а інша група не чекає")]
    public async Task Run_WhenQueuedActionIsCanceled()
    {
        using CancellationTokenSource cancellation = new();
        TaskCompletionSource release = new();
        Task first = _queue.RunAsync(GroupId, () => WriteAfterAsync(release.Task, "first"), _token).AsTask();
        Task canceled = _queue.RunAsync(GroupId, () => WriteAsync("canceled"), cancellation.Token).AsTask();
        Task third = _queue.RunAsync(GroupId, () => WriteAsync("third"), _token).AsTask();

        await cancellation.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => canceled.WaitAsync(Timeout));
        await _queue.RunAsync(OtherGroupId, () => WriteAsync("other"), _token);
        release.SetResult();
        await Task.WhenAll(first, third).WaitAsync(Timeout);

        Assert.Equal(["other", "first", "third"], _steps);
    }

    private async ValueTask WriteAfterAsync(Task signal, string step)
    {
        await signal;
        _steps.Add(step);
    }

    private ValueTask WriteAsync(string step)
    {
        _steps.Add(step);
        return ValueTask.CompletedTask;
    }
}
