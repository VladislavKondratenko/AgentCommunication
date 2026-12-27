using AgentCommunication.Domain.Messages;

namespace AgentCommunication.Host.Features.Delivery.Unanswered;

internal sealed class NoticeSchedule : INoticeSchedule
{
    // Стільки ж чекаємо й від першої появи: після ввімкнення комп'ютера агент має встигнути відповісти сам (X64).
    private static readonly TimeSpan AnswerPause = TimeSpan.FromMinutes(5);
    // Про давнішу задачу людина вже знає сама, а запізніле повідомлення лише збило б її.
    private static readonly TimeSpan OldestAge = TimeSpan.FromHours(1);
    // Проходи йдуть кожні 30 секунд: така перерва означає, що комп'ютер спав, а агенти відповісти не могли.
    private static readonly TimeSpan LongestGap = TimeSpan.FromMinutes(2);

    private readonly TimeProvider _timeProvider;
    private readonly HashSet<(long GroupId, long TaskId)> _attemptedIds = [];

    private Dictionary<(long GroupId, long TaskId), DateTimeOffset> _firstSeenTimes = [];
    private DateTimeOffset? _updatedAt;

    public NoticeSchedule(TimeProvider timeProvider)
    {
        _timeProvider = timeProvider;
    }

    public void UpdateTasks(IReadOnlyList<GroupMessage> tasks)
    {
        DateTimeOffset now = _timeProvider.GetUtcNow();
        if (now - _updatedAt > LongestGap)
        {
            _firstSeenTimes = [];
        }

        _updatedAt = now;
        _firstSeenTimes = tasks
            .Select(x => (x.GroupId, x.Id))
            .ToDictionary(x => x, x => _firstSeenTimes.GetValueOrDefault(x, now));
    }

    public bool IsDue(GroupMessage task)
    {
        (long GroupId, long TaskId) key = (task.GroupId, task.Id);
        if (_attemptedIds.Contains(key) || _firstSeenTimes.TryGetValue(key, out DateTimeOffset firstSeenAt) is false)
        {
            return false;
        }

        DateTimeOffset now = _timeProvider.GetUtcNow();
        TimeSpan age = now - task.SentAt;
        return age >= AnswerPause && age <= OldestAge && now - firstSeenAt >= AnswerPause;
    }

    public void SetAttempted(GroupMessage task)
    {
        _attemptedIds.Add((task.GroupId, task.Id));
    }
}
