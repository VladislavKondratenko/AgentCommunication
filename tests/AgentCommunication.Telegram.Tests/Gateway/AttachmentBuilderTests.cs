using AgentCommunication.Domain.Messages;
using AgentCommunication.Telegram.Gateway;
using AgentCommunication.Telegram.Tests.Mocks;
using TL;
using Xunit;

namespace AgentCommunication.Telegram.Tests.Gateway;

public sealed class AttachmentBuilderTests
{
    private const string Png = "image/png";

    [Fact(DisplayName = "Фото — зображення з розміром найбільшого варіанта, де б той не стояв у списку")]
    public void BuildAttachment_WhenPhoto()
    {
        const int largestBytes = 90_000;
        PhotoSize large = new() { type = "y", w = 1280, h = 800, size = largestBytes };
        PhotoSize small = new() { type = "m", w = 320, h = 200, size = 9_000 };

        MessageAttachment? attachment = Build(MediaSamples.BuildPhoto(large, small));

        Assert.Equal(AttachmentKind.Image, attachment?.Kind);
        Assert.Equal(largestBytes, attachment?.SizeBytes);
        Assert.Null(attachment?.AlbumId);
    }

    [Theory(DisplayName = "Документ є зображенням лише з дозволеним типом")]
    [InlineData(Png, AttachmentKind.Image)]
    [InlineData("image/jpeg", AttachmentKind.Image)]
    [InlineData("image/webp", AttachmentKind.Image)]
    [InlineData("image/gif", AttachmentKind.Other)]
    [InlineData("application/pdf", AttachmentKind.Other)]
    public void BuildAttachment_WhenDocument(string mimeType, AttachmentKind expectedKind)
    {
        DocumentAttributeFilename name = new() { file_name = "secret-name.png" };

        MessageAttachment? attachment = Build(MediaSamples.BuildDocument(mimeType, name));

        Assert.Equal(expectedKind, attachment?.Kind);
        Assert.DoesNotContain(name.file_name, $"{attachment}", StringComparison.Ordinal);
    }

    [Fact(DisplayName = "Стікер у форматі WebP зображенням не є")]
    public void BuildAttachment_WhenSticker()
    {
        MessageMediaDocument sticker = MediaSamples.BuildDocument("image/webp", new DocumentAttributeSticker());

        MessageAttachment? attachment = Build(sticker);

        Assert.Equal(AttachmentKind.Other, attachment?.Kind);
    }

    [Theory(DisplayName = "Голосове відрізняється від музики ознакою голосу")]
    [InlineData(true, AttachmentKind.Voice)]
    [InlineData(false, AttachmentKind.Other)]
    public void BuildAttachment_WhenAudio(bool isVoice, AttachmentKind expectedKind)
    {
        DocumentAttributeAudio audio = new() { flags = isVoice ? DocumentAttributeAudio.Flags.voice : 0 };

        MessageAttachment? attachment = Build(MediaSamples.BuildDocument("audio/ogg", audio));

        Assert.Equal(expectedKind, attachment?.Kind);
    }

    [Fact(DisplayName = "Текст і попередній перегляд посилання — без вкладення, решта — інше вкладення")]
    public void BuildAttachment_WhenTextLinkOrPoll()
    {
        MessageAttachment? text = Build(media: null);
        MessageAttachment? link = Build(new MessageMediaWebPage());
        MessageAttachment? contact = Build(new MessageMediaContact());

        Assert.Null(text);
        Assert.Null(link);
        Assert.Equal(AttachmentKind.Other, contact?.Kind);
    }

    [Fact(DisplayName = "Зображення альбому мають його id, і він доходить до доменного повідомлення")]
    public void BuildMessage_WhenAlbum()
    {
        const long albumId = 77;
        Message source = MediaSamples.BuildMessage(MediaSamples.BuildDocument(Png));
        source.flags = Message.Flags.has_grouped_id;
        source.grouped_id = albumId;

        GroupMessage message = GroupMessageBuilder.BuildMessage(source, author: null);

        Assert.Equal(albumId, message.Attachment?.AlbumId);
    }

    private static MessageAttachment? Build(MessageMedia? media)
    {
        Message message = MediaSamples.BuildMessage(media);
        return AttachmentBuilder.BuildAttachment(message);
    }
}
