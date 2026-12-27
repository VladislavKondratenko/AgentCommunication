using AgentCommunication.Host.Features.Delivery.Sync;

namespace AgentCommunication.Host.Features.Delivery.Questions;

internal sealed class QuestionSchedule : IQuestionSchedule
{
    // Без блокування: ним користується лише один послідовний цикл.
    private readonly Dictionary<long, GroupRetry> _retries = [];
    private readonly TimeProvider _timeProvider;

    public QuestionSchedule(TimeProvider timeProvider)
    {
        _timeProvider = timeProvider;
    }

    public bool IsDue(long groupId)
    {
        GroupRetry? retry = _retries.GetValueOrDefault(groupId);
        return retry is null || _timeProvider.GetUtcNow() >= retry.RetryAt;
    }

    public bool IsFailing(long groupId)
    {
        return _retries.ContainsKey(groupId);
    }

    public void SetFailed(long groupId)
    {
        TimeSpan? previousPause = _retries.GetValueOrDefault(groupId)?.Pause;
        TimeSpan pause = RetryPause.ComputeNext(previousPause);
        _retries[groupId] = new() { Pause = pause, RetryAt = _timeProvider.GetUtcNow() + pause };
    }

    public void ResetFailures(long groupId)
    {
        _retries.Remove(groupId);
    }

    public void RemoveOtherGroups(IReadOnlyCollection<long> groupIds)
    {
        foreach (long groupId in _retries.Keys.Except(groupIds).ToList())
        {
            _retries.Remove(groupId);
        }
    }
}
