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
        IReadOnlyList<MessageEntity> mentions = FindLeadingMentions(text, entities);
        if (mentions.Count == 0)
        {
            return MessageAddressee.None;
        }

        return mentions.Any(x => IsOwner(x, text, owner)) ? MessageAddressee.Owner : MessageAddressee.Other;
    }

    // Зсуви Telegram рахує в одиницях UTF-16, як і рядки C#, тож текст тут має бути той самий, незмінений.
    private static List<MessageEntity> FindLeadingMentions(string text, MessageEntity[] entities)
    {
        List<MessageEntity> mentions = [.. entities.Where(x => IsMention(x) && IsInside(x, text))];
        List<MessageEntity> leading = [];

        int position = SkipSeparators(text, FindTagEnd(text));
        while (mentions.Find(x => x.offset == position) is MessageEntity mention)
        {
            leading.Add(mention);
            position = SkipSeparators(text, position + mention.length);
        }

        return leading;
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
    private static bool IsSeparator(char character) => char.IsWhiteSpace(character) || character is ':' or ',';
}
