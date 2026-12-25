using AgentCommunication.Domain.Connection;
using TL;

namespace AgentCommunication.Telegram.Gateway;

/// <summary>Чати бібліотеки → групи для вікна.</summary>
internal static class GroupSummaryBuilder
{
    // Стара група лишається в Telegram після перетворення, іноді ще як активна: писати треба вже в супергрупу.
    public static bool IsActiveGroup(ChatBase chat)
    {
        return chat switch
        {
            Channel channel => channel.IsActive && channel.flags.HasFlag(Channel.Flags.megagroup),
            Chat basicGroup => basicGroup.IsActive && basicGroup.migrated_to is null,
            _ => false,
        };
    }

    public static InputChannelBase? FindConversionLink(IEnumerable<ChatBase> chats, long chatId) =>
        chats.OfType<Chat>().FirstOrDefault(chat => chat.id == chatId)?.migrated_to;

    public static GroupSummary? BuildLinked(IEnumerable<ChatBase> chats, InputChannelBase link)
    {
        Channel? supergroup = chats.OfType<Channel>().FirstOrDefault(channel => channel.id == link.ChannelId);
        return supergroup is null ? null : BuildSummary(supergroup);
    }

    public static GroupSummary BuildSummary(ChatBase chat)
    {
        bool isSupergroup = chat is Channel;
        return new()
        {
            Id = isSupergroup ? GroupIdFormat.FormatSupergroupId(chat.ID) : GroupIdFormat.FormatBasicGroupId(chat.ID),
            Title = chat.Title,
            MemberCount = chat switch
            {
                Channel channel => channel.participants_count,
                Chat basicGroup => basicGroup.participants_count,
                _ => 0,
            },
            IsSupergroup = isSupergroup,
        };
    }
}
