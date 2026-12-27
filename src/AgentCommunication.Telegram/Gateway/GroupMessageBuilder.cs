using AgentCommunication.Domain.Messages;
using TL;

namespace AgentCommunication.Telegram.Gateway;

/// <summary>Повідомлення бібліотеки → доменне: тут похідні значення, тож це не мапер (A3).</summary>
internal static class GroupMessageBuilder
{
    public static GroupMessage BuildMessage(Message message, IPeerInfo? author, User owner)
    {
        // Без автора пише анонімний адміністратор: тоді автором Telegram вважає саму групу.
        Peer authorPeer = message.from_id ?? message.peer_id;
        long authorId = ComputePeerId(authorPeer);

        return new()
        {
            GroupId = ComputePeerId(message.peer_id),
            Id = message.id,
            AuthorId = authorId,
            AuthorName = BuildName(author) ?? BuildUnknownName(authorId),
            Text = message.message ?? string.Empty,
            SentAt = ConvertTime(message.date),
            EditedAt = FindEditTime(message),
            ReplyToId = FindReplyTarget(message),
            Attachment = AttachmentBuilder.BuildAttachment(message),
            Addressee = AddresseeBuilder.BuildAddressee(message, owner),
        };
    }

    public static GroupMessage BuildMessage(Message message, MessageContext context)
    {
        Peer authorPeer = message.from_id ?? message.peer_id;
        IPeerInfo? author = context.Peers.UserOrChat(authorPeer);
        return BuildMessage(message, author, context.Owner);
    }

    // Реакції теж змінюють дату редагування, але таку зміну Telegram позначає прихованою.
    public static DateTimeOffset? FindEditTime(Message message)
    {
        bool isEdited = message.flags.HasFlag(Message.Flags.has_edit_date);
        bool isEditHidden = message.flags.HasFlag(Message.Flags.edit_hide);
        return isEdited && isEditHidden is false ? ConvertTime(message.edit_date) : null;
    }

    // Навмисно не User.phone: номер телефону за межу не виходить (A15).
    public static string? BuildName(IPeerInfo? peer)
    {
        string? name = peer switch
        {
            User user => $"{user.first_name} {user.last_name}".Trim(),
            ChatBase chat => chat.Title,
            _ => null,
        };
        return string.IsNullOrWhiteSpace(name) ? peer?.MainUsername : name;
    }

    // Без слова «користувач»: ім'я записується у фоні, де мови читача ще не знають.
    public static string BuildUnknownName(long peerId) => $"id {peerId}";

    public static DateTimeOffset ConvertTime(DateTime utcTime)
    {
        DateTime time = DateTime.SpecifyKind(utcTime, DateTimeKind.Utc);
        return new(time);
    }

    public static long ComputePeerId(Peer peer)
    {
        return peer switch
        {
            PeerChannel channel => GroupIdFormat.FormatSupergroupId(channel.channel_id),
            PeerChat chat => GroupIdFormat.FormatBasicGroupId(chat.chat_id),
            _ => peer.ID,
        };
    }

    // У групі з темами кожне повідомлення формально «відповідає» на початок теми, а відповідь з іншого чату має чужий id.
    private static long? FindReplyTarget(Message message)
    {
        if (message.reply_to is not MessageReplyHeader { reply_to_msg_id: not 0, reply_to_peer_id: null } reply)
        {
            return null;
        }

        bool isOnlyTopicMark = reply.flags.HasFlag(MessageReplyHeader.Flags.forum_topic) && reply.reply_to_top_id == 0;
        return isOnlyTopicMark ? null : reply.reply_to_msg_id;
    }
}
