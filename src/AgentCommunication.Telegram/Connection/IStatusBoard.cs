using AgentCommunication.Domain.Connection;
using AgentCommunication.Telegram.Notices;

namespace AgentCommunication.Telegram.Connection;

/// <summary>Поточний стан для вікна; пишуть його фоновий цикл і команди, читають будь-коли.</summary>
internal interface IStatusBoard
{
    /// <summary>Текст помилки будується тут — мовою того, хто питає.</summary>
    public ConnectionStatus BuildStatus();
    /// <summary>Чому сесію не збережено; видно, лише доки з'єднання працює. Збережено — null.</summary>
    public void SetSavingNotice(Notice? notice);
    public void SetKey(ApiKey key);
    public void Publish(StatusSnapshot snapshot);
}
