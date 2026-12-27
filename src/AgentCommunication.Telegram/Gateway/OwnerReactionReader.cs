using AgentCommunication.Domain.Messages;
using TL;
using WTelegram;

namespace AgentCommunication.Telegram.Gateway;

/// <summary>Реакції власника на повідомлення групи в межах одного з'єднання.</summary>
internal sealed class OwnerReactionReader
{
    private readonly Client _client;
    private readonly LibraryCallRunner _calls;
    private readonly SupergroupFinder _groups;

    public OwnerReactionReader(Client client, LibraryCallRunner calls, SupergroupFinder groups)
    {
        _client = client;
        _calls = calls;
        _groups = groups;
    }

    public async ValueTask<IReadOnlyDictionary<long, OwnerReaction>> ReadAsync(
        ReactionQuery query, CancellationToken cancellationToken)
    {
        Channel group = await _groups.FindAsync(query.GroupId, cancellationToken);
        InputMessage[] messageIds = [.. query.MessageIds.Select(id => new InputMessageID { id = (int)id })];
        Messages_MessagesBase answer = await _calls.RunAsync(
            () => _client.Channels_GetMessages(group, messageIds), cancellationToken);
        return OwnerReactionBuilder.BuildReactions(answer, query);
    }
}
