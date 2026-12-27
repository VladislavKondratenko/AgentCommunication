namespace AgentCommunication.Host.Features.Delivery.Questions;

/// <summary>Паузи груп, чиї реакції не вдалося прочитати: збій однієї групи не затримує інших, а «зачекай» від Telegram — усіх.</summary>
internal interface IQuestionSchedule
{
    public bool IsDue(long groupId);
    public bool IsFailing(long groupId);
    public void SetFailed(long groupId);
    /// <summary>Telegram обмежує весь акаунт, а не групу (A13): жодна група не перевіряється до кінця цього строку.</summary>
    public void SetFloodWait(TimeSpan duration);
    public void ResetFailures(long groupId);
    /// <summary>Забуває групи без відкритих запитань; без з'єднання — усі. Обмеження акаунта лишається.</summary>
    public void RemoveOtherGroups(IReadOnlyCollection<long> groupIds);
}
