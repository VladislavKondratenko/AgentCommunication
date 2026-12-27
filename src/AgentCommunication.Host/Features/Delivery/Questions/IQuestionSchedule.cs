namespace AgentCommunication.Host.Features.Delivery.Questions;

/// <summary>Паузи груп, чиї реакції не вдалося прочитати: збій однієї групи не затримує інших.</summary>
internal interface IQuestionSchedule
{
    public bool IsDue(long groupId);
    public bool IsFailing(long groupId);
    public void SetFailed(long groupId);
    public void ResetFailures(long groupId);
    /// <summary>Забуває групи без відкритих запитань; без з'єднання — усі.</summary>
    public void RemoveOtherGroups(IReadOnlyCollection<long> groupIds);
}
