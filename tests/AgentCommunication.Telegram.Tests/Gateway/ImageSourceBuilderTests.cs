using AgentCommunication.Telegram.Gateway;
using AgentCommunication.Telegram.Notices;
using AgentCommunication.Telegram.Tests.Mocks;
using TL;
using Xunit;

namespace AgentCommunication.Telegram.Tests.Gateway;

public sealed class ImageSourceBuilderTests
{
    private const long ForeignChannelId = 99;

    private static readonly ImageQuery Query = new()
    {
        GroupId = MediaSamples.GroupId,
        MessageId = MediaSamples.MessageId,
    };

    [Fact(DisplayName = "Документ на самій межі розміру завантажується цілим, а не мініатюрою")]
    public void BuildSource_WhenDocumentIsAtLimit()
    {
        Message message = MediaSamples.BuildMessage(MediaSamples.BuildSizedImage(ImageLimits.MaximumBytes));

        ImageSource source = ImageSourceBuilder.BuildSource(MediaSamples.BuildAnswer(message), Query);

        InputDocumentFileLocation location = Assert.IsType<InputDocumentFileLocation>(source.Location);
        Assert.True(string.IsNullOrEmpty(location.thumb_size));
        Assert.Equal(MediaSamples.DataCenterId, source.DataCenterId);
        Assert.Equal(ImageLimits.MaximumBytes, source.SizeBytes);
    }

    [Fact(DisplayName = "Із фото береться найбільший варіант")]
    public void BuildSource_WhenPhoto()
    {
        PhotoSize large = new() { type = "y", w = 1280, h = 800, size = 90_000 };
        PhotoSize small = new() { type = "m", w = 320, h = 200, size = 9_000 };
        Message message = MediaSamples.BuildMessage(MediaSamples.BuildPhoto(large, small));

        ImageSource source = ImageSourceBuilder.BuildSource(MediaSamples.BuildAnswer(message), Query);

        InputPhotoFileLocation location = Assert.IsType<InputPhotoFileLocation>(source.Location);
        Assert.Equal(large.type, location.thumb_size);
        Assert.Equal(large.size, source.SizeBytes);
    }

    [Fact(DisplayName = "Завелике за заявленим розміром не завантажується")]
    public void BuildSource_WhenImageIsTooLarge()
    {
        MessageMediaDocument tooLarge = MediaSamples.BuildSizedImage(ImageLimits.MaximumBytes + 1);
        Message message = MediaSamples.BuildMessage(tooLarge);

        AssertRefused(NoticeCode.ImageTooLarge, message);
    }

    [Fact(DisplayName = "Повідомлення з іншої групи відкидається, навіть якщо id збігся")]
    public void BuildSource_WhenGroupIsForeign()
    {
        Message message = MediaSamples.BuildMessage(MediaSamples.BuildSizedImage(1));
        message.peer_id = new PeerChannel { channel_id = ForeignChannelId };

        AssertRefused(NoticeCode.ImageMissing, message);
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

        AssertRefused(NoticeCode.ImageMissing, deleted);
        AssertRefused(NoticeCode.ImageMissing, other);
        AssertRefused(NoticeCode.ImageMissing, text);
        AssertRefused(NoticeCode.ImageMissing, voice);
        AssertRefused(NoticeCode.ImageMissing, emptyPhoto);
    }

    private static void AssertRefused(NoticeCode expectedCode, MessageBase message)
    {
        Messages_ChannelMessages answer = MediaSamples.BuildAnswer(message);

        GatewayException exception = Assert.Throws<GatewayException>(
            () => ImageSourceBuilder.BuildSource(answer, Query));

        Assert.Equal(GatewayFailure.InvalidRequest, exception.Failure);
        Assert.Equal(expectedCode, exception.Notice.Code);
    }
}
