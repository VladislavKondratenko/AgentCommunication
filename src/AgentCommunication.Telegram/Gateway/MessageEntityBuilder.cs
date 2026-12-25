using AgentCommunication.Domain.Messages;
using TL;

namespace AgentCommunication.Telegram.Gateway;

/// <summary>Вигляд частин повідомлення мовою Telegram.</summary>
internal static class MessageEntityBuilder
{
    /// <summary>Null — звичайний текст.</summary>
    public static MessageEntity[]? BuildEntities(IReadOnlyList<MessageSpan> spans)
    {
        return spans.Count == 0 ? null : [.. spans.Select(BuildEntity).OfType<MessageEntity>()];
    }

    private static MessageEntity? BuildEntity(MessageSpan span)
    {
        return span.Style switch
        {
            MessageStyle.Bold => new MessageEntityBold { offset = span.Offset, length = span.Length },
            MessageStyle.Italic => new MessageEntityItalic { offset = span.Offset, length = span.Length },
            MessageStyle.Quote => new MessageEntityBlockquote
            {
                offset = span.Offset,
                length = span.Length,
                flags = MessageEntityBlockquote.Flags.collapsed,
            },
            _ => null,
        };
    }
}
