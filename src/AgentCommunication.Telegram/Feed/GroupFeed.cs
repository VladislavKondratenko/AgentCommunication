using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Threading.Channels;
using AgentCommunication.Domain.Errors;
using AgentCommunication.Telegram.Resources;

namespace AgentCommunication.Telegram.Feed;

/// <summary>Стрічка не залежить від з'єднання, тож читач не помічає перепідключень.</summary>
internal sealed class GroupFeed : IGroupFeed, IGroupEventPublisher
{
    // Читач, що відстав на стільки подій, швидше перечитає історію; без межі черга росла б до кінця пам'яті.
    private const int ReaderCapacity = 10_000;

    private readonly IGroupWhitelist _whitelist;
    private readonly ConcurrentDictionary<Channel<GroupEvent>, bool> _readers = new();

    public GroupFeed(IGroupWhitelist whitelist)
    {
        _whitelist = whitelist;
    }

    public void Publish(GroupEvent groupEvent)
    {
        foreach (Channel<GroupEvent> reader in _readers.Keys)
        {
            if (reader.Writer.TryWrite(groupEvent) is false)
            {
                reader.Writer.TryComplete();
            }
        }
    }

    public void CloseReaders()
    {
        foreach (Channel<GroupEvent> reader in _readers.Keys)
        {
            reader.Writer.TryComplete();
        }
    }

    public async IAsyncEnumerable<GroupEvent> ReadAllAsync([EnumeratorCancellation] CancellationToken cancellationToken)
    {
        Channel<GroupEvent> events = Channel.CreateBounded<GroupEvent>(ReaderCapacity);
        _readers[events] = true;
        try
        {
            // Друга перевірка: групу могли прибрати з білого списку, доки подія чекала в черзі.
            IAsyncEnumerable<GroupEvent> allowed = events.Reader
                .ReadAllAsync(cancellationToken)
                .Where(groupEvent => _whitelist.IsAllowed(groupEvent.GroupId));
            await foreach (GroupEvent groupEvent in allowed)
            {
                yield return groupEvent;
            }
        }
        finally
        {
            _readers.TryRemove(events, out _);
        }

        // Черга закінчується лише через втрату подій; мовчазний кінець читач сприйняв би як «нових немає».
        throw new DomainException(ErrorCode.TelegramFailed, Texts.EventsMissed);
    }
}
