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

    [Theory(DisplayName = "Документ є зображенням лише з дозволеним типом, решта з назвою — файл; назву має лише файл")]
    [InlineData(Png, AttachmentKind.Image)]
    [InlineData("image/jpeg", AttachmentKind.Image)]
    [InlineData("image/webp", AttachmentKind.Image)]
    [InlineData("image/gif", AttachmentKind.File)]
    [InlineData("application/pdf", AttachmentKind.File)]
    [InlineData("application/octet-stream", AttachmentKind.File)]
    public void BuildAttachment_WhenDocument(string mimeType, AttachmentKind expectedKind)
    {
        DocumentAttributeFilename name = new() { file_name = "name.bin" };
        string? expectedName = expectedKind == AttachmentKind.File ? name.file_name : null;

        MessageAttachment? attachment = Build(MediaSamples.BuildDocument(mimeType, name));

        Assert.Equal(expectedKind, attachment?.Kind);
        Assert.Equal(expectedName, attachment?.FileName);
    }

    [Fact(DisplayName = "Документ без назви файлом не є")]
    public void BuildAttachment_WhenNameIsMissing()
    {
        MessageAttachment? attachment = Build(MediaSamples.BuildDocument("application/pdf"));

        Assert.Equal(AttachmentKind.Other, attachment?.Kind);
    }

    [Fact(DisplayName = "Стікер, емодзі, відео, анімація й музика з назвою файлом не є, голосове лишається голосовим")]
    public void BuildAttachment_WhenMediaHasName()
    {
        DocumentAttribute[] marks =
        [
            new DocumentAttributeSticker(),
            new DocumentAttributeCustomEmoji(),
            new DocumentAttributeVideo(),
            new DocumentAttributeAnimated(),
            new DocumentAttributeAudio(),
        ];
        DocumentAttributeAudio voiceMark = new() { flags = DocumentAttributeAudio.Flags.voice };

        MessageAttachment?[] media = [.. marks.Select(BuildNamed)];
        MessageAttachment? voice = BuildNamed(voiceMark);

        Assert.All(media, x => Assert.Equal(AttachmentKind.Other, x?.Kind));
        Assert.All(media, x => Assert.Null(x?.FileName));
        Assert.Equal(AttachmentKind.Voice, voice?.Kind);
        Assert.Null(voice?.FileName);
    }

    [Fact(DisplayName = "Назва з самих невидимих символів: файл є, назви немає")]
    public void BuildAttachment_WhenNameIsInvisible()
    {
        DocumentAttributeFilename name = new() { file_name = "\u200B\n" };

        MessageAttachment? attachment = Build(MediaSamples.BuildDocument("text/plain", name));

        Assert.Equal(AttachmentKind.File, attachment?.Kind);
        Assert.Null(attachment?.FileName);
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

        GroupMessage message = GroupMessageBuilder.BuildMessage(source, author: null, OwnerSamples.BuildOwner());

        Assert.Equal(albumId, message.Attachment?.AlbumId);
    }

    private static MessageAttachment? BuildNamed(DocumentAttribute mark)
    {
        DocumentAttributeFilename name = new() { file_name = "media.bin" };
        return Build(MediaSamples.BuildDocument("application/octet-stream", name, mark));
    }

    private static MessageAttachment? Build(MessageMedia? media)
    {
        Message message = MediaSamples.BuildMessage(media);
        return AttachmentBuilder.BuildAttachment(message);
    }
}
