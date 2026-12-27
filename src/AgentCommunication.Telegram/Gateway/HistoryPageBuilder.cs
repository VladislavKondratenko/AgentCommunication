using AgentCommunication.Domain.Messages;
using TL;

namespace AgentCommunication.Telegram.Gateway;

internal static class HistoryPageBuilder
{
    public static HistoryPage BuildPage(Messages_MessagesBase history, User owner)
    {
        MessageContext context = new() { Peers = history, Owner = owner };
        List<MessageBase> entries = [.. history.Messages.Where(entry => entry is not MessageEmpty).OrderBy(entry => entry.ID)];
        List<Message> sources = [.. entries.OfType<Message>()];
        IEnumerable<GroupMessage> messages = sources.Select(message => GroupMessageBuilder.BuildMessage(message, context));
        IEnumerable<Message> outgoing = sources.Where(message => message.flags.HasFlag(Message.Flags.out_));
        MessageBase? oldest = entries.FirstOrDefault();

        return new()
        {
            Messages = [.. messages],
            OutgoingIds = [.. outgoing.Select(message => (long)message.id)],
            NewestId = entries.LastOrDefault()?.ID,
            OldestId = oldest?.ID,
            OldestAt = oldest is null ? null : GroupMessageBuilder.ConvertTime(oldest.Date),
        };
    }
}
