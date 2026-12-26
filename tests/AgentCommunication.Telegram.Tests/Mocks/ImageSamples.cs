using AgentCommunication.Domain.Messages;

namespace AgentCommunication.Telegram.Tests.Mocks;

/// <summary>Зображення до надсилання й повідомлення, якими вони стають у групі.</summary>
internal static class ImageSamples
{
    public const long GroupId = -1000000000042;
    public const long AccountId = 501;
    public const string MarkedCaption = "🤖 Макет вікна";

    public static OutgoingImage BuildImage(byte[] content) =>
        new() { Content = content, FileName = "image.png", MimeType = "image/png", IsFile = false };

    public static OutgoingMessage BuildOutgoing(string caption) => new() { GroupId = GroupId, Text = caption };

    public static GroupMessage BuildMessage(long id, AttachmentKind kind)
    {
        return new()
        {
            GroupId = GroupId,
            Id = id,
            AuthorId = AccountId,
            AuthorName = "Olena",
            Text = MarkedCaption,
            SentAt = DateTimeOffset.UnixEpoch,
            Attachment = kind == AttachmentKind.None ? null : new() { Kind = kind },
        };
    }
}
