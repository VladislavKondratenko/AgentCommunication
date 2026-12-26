using AgentCommunication.Domain.Messages;

namespace AgentCommunication.Host.Features.Delivery.Inbox;

/// <summary>Текст голосового в листі. Історія групи його не має, тож порівнювати й оновлювати лист треба з огляду на це.</summary>
internal static class LetterTranscript
{
    public static Letter ReplaceText(Letter letter, string? transcript)
    {
        GroupMessage message = ReplaceText(letter.Content.Message, transcript);
        return letter with { Content = letter.Content with { Message = message } };
    }

    public static GroupMessage ReplaceText(GroupMessage message, string? transcript)
    {
        return message.Attachment is MessageAttachment attachment
            ? message with { Attachment = attachment with { Transcript = transcript } }
            : message;
    }

    /// <summary>Новий підпис чи інший адресат не змінює самого голосового: удруге його не розшифровуємо.</summary>
    public static Letter RestoreText(Letter letter, IReadOnlyList<Letter> obsolete)
    {
        string? known = obsolete
            .Where(x => x.Content.Message.Id == letter.Content.Message.Id)
            .Select(x => x.Content.Message.Attachment?.Transcript)
            .FirstOrDefault(x => x is not null);
        return known is not null && letter.Content.Message.Attachment is { Kind: AttachmentKind.Voice }
            ? ReplaceText(letter, known)
            : letter;
    }
}
