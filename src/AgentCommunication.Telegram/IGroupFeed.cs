namespace AgentCommunication.Telegram;

/// <summary>Нові, змінені й видалені повідомлення груп із білого списку.</summary>
public interface IGroupFeed
{
    public IAsyncEnumerable<GroupEvent> ReadAllAsync(CancellationToken cancellationToken);
}
