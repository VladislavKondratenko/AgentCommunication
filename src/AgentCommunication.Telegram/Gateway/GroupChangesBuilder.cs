using TL;

namespace AgentCommunication.Telegram.Gateway;

internal static class GroupChangesBuilder
{
    public static GroupChanges BuildChanges(Updates_ChannelDifferenceBase difference)
    {
        IEnumerable<Update> updates = difference.OtherUpdates ?? [];
        IEnumerable<GroupEvent> added = difference.NewMessages
            .OfType<Message>()
            .Select(message => GroupEventReader.BuildEvent(GroupEventKind.Added, message, difference));
        IEnumerable<GroupEvent> changed = updates.SelectMany(update => GroupEventReader.ReadEvents(update, difference));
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
