using TL;

namespace AgentCommunication.Telegram.Gateway;

internal static class GroupChangesBuilder
{
    public static GroupChanges BuildChanges(Updates_ChannelDifferenceBase difference, User owner)
    {
        MessageContext context = new() { Peers = difference, Owner = owner };
        IEnumerable<Update> updates = difference.OtherUpdates ?? [];
        IEnumerable<GroupEvent> added = difference.NewMessages
            .OfType<Message>()
            .Select(message => GroupEventReader.BuildEvent(GroupEventKind.Added, message, context));
        IEnumerable<GroupEvent> changed = updates.SelectMany(update => GroupEventReader.ReadEvents(update, context));
        bool isTruncated = difference is Updates_ChannelDifferenceTooLong;

        return new()
        {
            Events = [.. added, .. changed],
            Position = difference.Pts,
            IsFinal = difference.Final || isTruncated,
            IsTruncated = isTruncated,
        };
    }
}
