using AgentCommunication.Domain.Messages;

namespace AgentCommunication.Host.Features.Delivery.Unanswered;

/// <summary>Коли писати, що на задачу ніхто не відповів, і про які вже писали (X64). Лише в пам'яті процесу.</summary>
internal interface INoticeSchedule
{
    /// <summary>
    /// Запам'ятовує, відколи процес знає про кожну задачу без відповіді. Задачу, якої в переліку немає, забуває: після
    /// розриву зв'язку відлік починається знову. Так само після довгої перерви між викликами: комп'ютер спав.
    /// </summary>
    public void UpdateTasks(IReadOnlyList<GroupMessage> tasks);
    public bool IsDue(GroupMessage task);

    /// <summary>Більше спроб не буде, хоч би чим скінчилася ця: повідомлення могло дійти й після помилки.</summary>
    public void SetAttempted(GroupMessage task);
}
