using AgentCommunication.Domain.Messages;
using TL;

namespace AgentCommunication.Telegram.Gateway;

/// <summary>
/// Кому адресовано повідомлення (X57). Адресатом є лише згадка на самому початку, хіба що після хештегу; згадка далі в
/// тексті — просто частина розповіді.
/// </summary>
internal static class AddresseeBuilder
{
    private const char TagMark = '#';
    private const char TagWordConnector = '_';
    private const char UsernameMark = '@';

    public static MessageAddressee BuildAddressee(Message message, User owner)
    {
        string text = message.message ?? string.Empty;
        MessageEntity[] entities = message.entities ?? [];
        List<MessageEntity> mentions = [.. entities.Where(x => IsMention(x) && IsInside(x, text))];
        IReadOnlyList<MessageEntity> leading = FindLeadingMentions(text, mentions);
        if (leading.Count == 0)
        {
            return MessageAddressee.None;
        }

        return leading.Any(x => IsOwner(x, text, owner)) ? MessageAddressee.Owner : MessageAddressee.Other;
    }

    // Зсуви Telegram рахує в одиницях UTF-16, як і рядки C#, тож текст тут має бути той самий, незмінений.
    private static List<MessageEntity> FindLeadingMentions(string text, List<MessageEntity> mentions)
    {
        List<MessageEntity> leading = [];

        int tagEnd = FindTagEnd(text);
        MessageEntity? next = FindMentionAfter(text, mentions, tagEnd) ?? FindJoinedMention(text, tagEnd);
        while (next is not null)
        {
            leading.Add(next);
            next = FindMentionAfter(text, mentions, next.offset + next.length);
        }

        return leading;
    }

    private static MessageEntity? FindMentionAfter(string text, List<MessageEntity> mentions, int end)
    {
        int start = SkipSeparators(text, end);
        return mentions.Find(x => x.offset == start);
    }

    // «#task@name» без пробілу Telegram позначає одним хештегом, згадки в ньому не називає.
    private static MessageEntityMention? FindJoinedMention(string text, int tagEnd)
    {
        bool isJoined = tagEnd > 0 && tagEnd < text.Length
            && IsTagCharacter(text[tagEnd - 1]) && text[tagEnd] == UsernameMark;
        if (isJoined is false)
        {
            return null;
        }

        int nameStart = tagEnd + 1;
        int nameEnd = SkipWhile(text, nameStart, IsUsernameCharacter);
        return nameEnd == nameStart ? null : new() { offset = tagEnd, length = nameEnd - tagEnd };
    }

    private static bool IsMention(MessageEntity entity) => entity is MessageEntityMention or MessageEntityMentionName;

    private static bool IsInside(MessageEntity entity, string text) =>
        entity.length > 0 && entity.offset <= text.Length - entity.length;

    private static bool IsOwner(MessageEntity mention, string text, User owner)
    {
        // Людину без імені користувача Telegram згадує за id, а в тексті стоїть довільне ім'я.
        if (mention is MessageEntityMentionName named)
        {
            return named.user_id == owner.id;
        }

        string username = text.Substring(mention.offset, mention.length).TrimStart(UsernameMark);
        return owner.ActiveUsernames.Contains(username, StringComparer.OrdinalIgnoreCase);
    }

    private static int FindTagEnd(string text)
    {
        int start = SkipWhile(text, 0, char.IsWhiteSpace);
        bool hasTag = start < text.Length && text[start] == TagMark;
        return hasTag ? SkipWhile(text, start + 1, IsTagCharacter) : start;
    }

    private static int SkipSeparators(string text, int start) => SkipWhile(text, start, IsSeparator);

    private static int SkipWhile(string text, int start, Func<char, bool> isSkipped)
    {
        int position = start;
        while (position < text.Length && isSkipped(text[position]))
        {
            position++;
        }

        return position;
    }

    private static bool IsTagCharacter(char character) =>
        char.IsLetterOrDigit(character) || character == TagWordConnector;
    private static bool IsUsernameCharacter(char character) =>
        char.IsAsciiLetterOrDigit(character) || character == TagWordConnector;
    private static bool IsSeparator(char character) => char.IsWhiteSpace(character) || character is ':' or ',';
}
