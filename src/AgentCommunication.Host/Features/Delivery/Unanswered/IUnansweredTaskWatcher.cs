namespace AgentCommunication.Host.Features.Delivery.Unanswered;

/// <summary>Один прохід: на які задачі власника час написати, що їх ніхто не підтвердив (X64).</summary>
internal interface IUnansweredTaskWatcher
{
    public ValueTask CheckTasksAsync(CancellationToken cancellationToken);
}
