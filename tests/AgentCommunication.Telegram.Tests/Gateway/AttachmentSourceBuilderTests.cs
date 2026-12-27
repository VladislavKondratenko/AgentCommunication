using AgentCommunication.Domain.Messages;
using AgentCommunication.Telegram.Gateway;
using AgentCommunication.Telegram.Notices;
using AgentCommunication.Telegram.Tests.Mocks;
using TL;
using Xunit;

namespace AgentCommunication.Telegram.Tests.Gateway;

public sealed class AttachmentSourceBuilderTests
{
    private const long ForeignChannelId = 99;

    private static readonly AttachmentQuery Query = new()
    {
        GroupId = MediaSamples.GroupId,
        MessageId = MediaSamples.MessageId,
        Kind = AttachmentKind.Image,
    };

    private static readonly AttachmentQuery FileQuery = Query with { Kind = AttachmentKind.File };

    [Fact(DisplayName = "Документ на самій межі розміру завантажується цілим, а не мініатюрою")]
    public void BuildSource_WhenDocumentIsAtLimit()
    {
        Message message = MediaSamples.BuildMessage(MediaSamples.BuildSizedImage(AttachmentLimits.MaximumBytes));

        AttachmentSource source = AttachmentSourceBuilder.BuildSource(MediaSamples.BuildAnswer(message), Query);

        InputDocumentFileLocation location = Assert.IsType<InputDocumentFileLocation>(source.Location);
        Assert.True(string.IsNullOrEmpty(location.thumb_size));
        Assert.Equal(MediaSamples.DataCenterId, source.DataCenterId);
        Assert.Equal(AttachmentLimits.MaximumBytes, source.SizeBytes);
    }

    [Fact(DisplayName = "Із фото береться найбільший варіант")]
    public void BuildSource_WhenPhoto()
    {
        PhotoSize large = new() { type = "y", w = 1280, h = 800, size = 90_000 };
        PhotoSize small = new() { type = "m", w = 320, h = 200, size = 9_000 };
        Message message = MediaSamples.BuildMessage(MediaSamples.BuildPhoto(large, small));

        AttachmentSource source = AttachmentSourceBuilder.BuildSource(MediaSamples.BuildAnswer(message), Query);

        InputPhotoFileLocation location = Assert.IsType<InputPhotoFileLocation>(source.Location);
        Assert.Equal(large.type, location.thumb_size);
        Assert.Equal(large.size, source.SizeBytes);
    }

    [Fact(DisplayName = "Завелике за заявленим розміром не завантажується")]
    public void BuildSource_WhenImageIsTooLarge()
    {
        MessageMediaDocument tooLarge = MediaSamples.BuildSizedImage(AttachmentLimits.MaximumBytes + 1);
        Message message = MediaSamples.BuildMessage(tooLarge);

        AssertRefused(NoticeCode.ImageTooLarge, message, Query);
    }

    [Fact(DisplayName = "Файл на самій межі розміру завантажується, на байт більший — ні")]
    public void BuildSource_WhenFile()
    {
        Message atLimit = MediaSamples.BuildMessage(MediaSamples.BuildSizedFile(AttachmentLimits.MaximumBytes));
        MessageMediaDocument largeFile = MediaSamples.BuildSizedFile(AttachmentLimits.MaximumBytes + 1);
        Message tooLarge = MediaSamples.BuildMessage(largeFile);

        AttachmentSource source = AttachmentSourceBuilder.BuildSource(MediaSamples.BuildAnswer(atLimit), FileQuery);

        Assert.IsType<InputDocumentFileLocation>(source.Location);
        Assert.Equal(AttachmentLimits.MaximumBytes, source.SizeBytes);
        AssertRefused(NoticeCode.FileTooLarge, tooLarge, FileQuery);
    }

    [Fact(DisplayName = "Зображення не завантажується як файл, файл — як зображення, а відео — ніяк")]
    public void BuildSource_WhenKindIsOther()
    {
        DocumentAttributeFilename name = new() { file_name = "clip.mp4" };
        MessageMediaDocument clip = MediaSamples.BuildDocument("video/mp4", name, new DocumentAttributeVideo());
        Message image = MediaSamples.BuildMessage(MediaSamples.BuildSizedImage(1));
        Message file = MediaSamples.BuildMessage(MediaSamples.BuildSizedFile(1));
        Message video = MediaSamples.BuildMessage(clip);

        AssertRefused(NoticeCode.FileMissing, image, FileQuery);
        AssertRefused(NoticeCode.ImageMissing, file, Query);
        AssertRefused(NoticeCode.FileMissing, video, FileQuery);
        AssertRefused(NoticeCode.ImageMissing, video, Query);
    }

    [Fact(DisplayName = "Повідомлення з іншої групи відкидається, навіть якщо id збігся")]
    public void BuildSource_WhenGroupIsForeign()
    {
        Message message = MediaSamples.BuildMessage(MediaSamples.BuildSizedImage(1));
        message.peer_id = new PeerChannel { channel_id = ForeignChannelId };

        AssertRefused(NoticeCode.ImageMissing, message, Query);
    }

    [Fact(DisplayName = "Видалене повідомлення, інше id, самий текст, голосове й фото без варіантів — зображення немає")]
    public void BuildSource_WhenImageIsMissing()
    {
        Message other = MediaSamples.BuildMessage(MediaSamples.BuildSizedImage(1));
        other.id = MediaSamples.MessageId + 1;
        DocumentAttributeAudio audio = new() { flags = DocumentAttributeAudio.Flags.voice };
        MessageMediaDocument voiceMedia = MediaSamples.BuildDocument("audio/ogg", audio);
        MessageEmpty deleted = new() { id = MediaSamples.MessageId };
        Message text = MediaSamples.BuildMessage(media: null);
        Message voice = MediaSamples.BuildMessage(voiceMedia);
        Message emptyPhoto = MediaSamples.BuildMessage(MediaSamples.BuildPhoto());

        AssertRefused(NoticeCode.ImageMissing, deleted, Query);
        AssertRefused(NoticeCode.ImageMissing, other, Query);
        AssertRefused(NoticeCode.ImageMissing, text, Query);
        AssertRefused(NoticeCode.ImageMissing, voice, Query);
        AssertRefused(NoticeCode.ImageMissing, emptyPhoto, Query);
    }

    [Theory(DisplayName = "Час зміни — з того самого повідомлення, що й вміст; реакція зміною не є (X59)")]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public void BuildSource_WhenMessageIsEdited(bool isHidden, bool isExpected)
    {
        DateTime editTime = DateTime.UnixEpoch.AddDays(1);
        Message.Flags hidden = isHidden ? Message.Flags.edit_hide : 0;
        Message message = MediaSamples.BuildMessage(MediaSamples.BuildSizedFile(1));
        message.edit_date = editTime;
        message.flags = Message.Flags.has_edit_date | hidden;

        AttachmentSource source = AttachmentSourceBuilder.BuildSource(MediaSamples.BuildAnswer(message), FileQuery);

        DateTime? expected = isExpected ? editTime : null;
        Assert.Equal(expected, source.EditedAt?.UtcDateTime);
    }

    private static void AssertRefused(NoticeCode expectedCode, MessageBase message, AttachmentQuery query)
    {
        Messages_ChannelMessages answer = MediaSamples.BuildAnswer(message);

        GatewayException exception = Assert.Throws<GatewayException>(
            () => AttachmentSourceBuilder.BuildSource(answer, query));

        Assert.Equal(GatewayFailure.InvalidRequest, exception.Failure);
        Assert.Equal(expectedCode, exception.Notice.Code);
    }
}
