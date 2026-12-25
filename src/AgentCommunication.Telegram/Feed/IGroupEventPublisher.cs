namespace AgentCommunication.Telegram.Feed;

/// <summary>Роздає події всім, хто зараз читає стрічку.</summary>
internal interface IGroupEventPublisher
{
    public void Publish(GroupEvent groupEvent);
    /// <summary>Частину подій втрачено: читачі отримують помилку й мають перечитати історію.</summary>
    public void CloseReaders();
}
