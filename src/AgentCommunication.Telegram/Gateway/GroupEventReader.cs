using AgentCommunication.Domain.Messages;
using TL;

namespace AgentCommunication.Telegram.Gateway;

/// <summary>Оновлення бібліотеки → події групи.</summary>
internal static class GroupEventReader
{
    public static IReadOnlyList<GroupEvent> ReadEvents(Update? update, MessageContext context)
    {
        return update switch
        {
            UpdateNewChannelMessage { message: Message added } => [BuildEvent(GroupEventKind.Added, added, context)],
            UpdateEditChannelMessage { message: Message edited } => [BuildEvent(GroupEventKind.Edited, edited, context)],
            UpdateDeleteChannelMessages deleted => [.. deleted.messages.Select(id => BuildDeletion(deleted.channel_id, id))],
            _ => [],
        };
    }

    public static GroupEvent BuildEvent(GroupEventKind kind, Message source, MessageContext context)
    {
        GroupMessage message = GroupMessageBuilder.BuildMessage(source, context);
        return new() { Kind = kind, GroupId = message.GroupId, MessageId = message.Id, Message = message };
    }

    private static GroupEvent BuildDeletion(long channelId, int messageId)
    {
        return new()
        {
            Kind = GroupEventKind.Deleted,
            GroupId = GroupIdFormat.FormatSupergroupId(channelId),
            MessageId = messageId,
        };
    }
}
