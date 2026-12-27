using AgentCommunication.Domain.Errors;
using AgentCommunication.Domain.Messages;
using AgentCommunication.Telegram.Connection;
using AgentCommunication.Telegram.Gateway;
using AgentCommunication.Telegram.Messaging;
using AgentCommunication.Telegram.Notices;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Xunit;

namespace AgentCommunication.Telegram.Tests.Messaging;

public sealed class AttachmentReadingTests
{
    private const long GroupId = -1000000000042;
    private const long TooLongId = 1L + int.MaxValue;
    private const string Transcript = "готовий текст";

    private static readonly AttachmentQuery Image = new()
    {
        GroupId = GroupId,
        MessageId = 7,
        Kind = AttachmentKind.Image,
    };

    private static readonly VoiceQuery Voice = new() { GroupId = GroupId, MessageId = 7 };

    private readonly ITelegramGateway _gateway = Substitute.For<ITelegramGateway>();
    private readonly IGroupWhitelist _whitelist = Substitute.For<IGroupWhitelist>();
    private readonly GatewayHolder _holder = new();
    private readonly GroupMessenger _messenger;

    public AttachmentReadingTests()
    {
        _whitelist.IsAllowed(GroupId).Returns(true);
        _holder.SetCurrent(_gateway);
        _messenger = new(_holder, _whitelist, new HistoryReader(), Substitute.For<IMessageSender>());
    }

    [Fact(DisplayName = "Зображення й розшифровка дозволеної групи повертаються як є")]
    public async Task Read_WhenGroupIsAllowed()
    {
        AttachmentContent content = new() { Content = [1, 2, 3], EditedAt = DateTimeOffset.UnixEpoch };
        _gateway.DownloadAttachmentAsync(Image, Arg.Any<CancellationToken>()).Returns(content);
        _gateway.FindTranscriptAsync(Voice, Arg.Any<CancellationToken>()).Returns(Transcript);

        AttachmentContent downloaded = await _messenger.DownloadAttachmentAsync(Image, CancellationToken.None);
        string? transcript = await _messenger.FindTranscriptAsync(Voice, CancellationToken.None);

        Assert.Same(content, downloaded);
        Assert.Equal(Transcript, transcript);
    }

    [Fact(DisplayName = "Білий список перевіряється раніше за з'єднання: чужа група не читається")]
    public async Task Read_WhenGroupIsNotAllowed()
    {
        _whitelist.IsAllowed(GroupId).Returns(false);
        _holder.ClearCurrent();

        await AssertFailedAsync(ErrorCode.GroupNotAllowed, Image);
        await AssertFailedAsync(ErrorCode.GroupNotAllowed, Voice);
    }

    [Fact(DisplayName = "Без з'єднання — відмова")]
    public async Task Read_WhenNotConnected()
    {
        _holder.ClearCurrent();

        await AssertFailedAsync(ErrorCode.NotConnected, Image);
        await AssertFailedAsync(ErrorCode.NotConnected, Voice);
    }

    [Theory(DisplayName = "Немає вкладення чи завелике — помилка аргументів")]
    [InlineData((int)NoticeCode.ImageMissing)]
    [InlineData((int)NoticeCode.ImageTooLarge)]
    [InlineData((int)NoticeCode.FileMissing)]
    [InlineData((int)NoticeCode.FileTooLarge)]
    public async Task DownloadAttachmentAsync_WhenRefused(int notice)
    {
        GatewayException refusal = new(GatewayFailure.InvalidRequest, (NoticeCode)notice);
        _gateway.DownloadAttachmentAsync(Image, Arg.Any<CancellationToken>()).ThrowsAsync(refusal);

        await AssertFailedAsync(ErrorCode.InvalidInput, Image);
    }

    [Theory(DisplayName = "Неможливе id не перетворюється на id іншого повідомлення")]
    [InlineData(0)]
    [InlineData(TooLongId)]
    public async Task Read_WhenMessageIdIsImpossible(long messageId)
    {
        VoiceQuery voice = Voice with { MessageId = messageId };
        AttachmentQuery image = Image with { MessageId = messageId };
        AttachmentQuery file = image with { Kind = AttachmentKind.File };

        string? transcript = await _messenger.FindTranscriptAsync(voice, CancellationToken.None);

        Assert.Null(transcript);
        await AssertFailedAsync(ErrorCode.InvalidInput, image);
        await AssertFailedAsync(ErrorCode.InvalidInput, file);
        await _gateway.DidNotReceiveWithAnyArgs().DownloadAttachmentAsync(Image, default);
        await _gateway.DidNotReceiveWithAnyArgs().FindTranscriptAsync(Voice, default);
    }

    [Fact(DisplayName = "Втрата з'єднання під час розшифровки — помилка зв'язку, а не «не розшифровано»")]
    public async Task FindTranscriptAsync_WhenConnectionIsLost()
    {
        GatewayException failure = new(GatewayFailure.Unavailable, NoticeCode.NoConnection);
        _gateway.FindTranscriptAsync(Voice, Arg.Any<CancellationToken>()).ThrowsAsync(failure);

        await AssertFailedAsync(ErrorCode.NotConnected, Voice);
    }

    private async Task AssertFailedAsync(ErrorCode expectedCode, AttachmentQuery query)
    {
        DomainException exception = await Assert.ThrowsAsync<DomainException>(
            () => _messenger.DownloadAttachmentAsync(query, CancellationToken.None).AsTask());
        Assert.Equal(expectedCode, exception.Code);
    }

    private async Task AssertFailedAsync(ErrorCode expectedCode, VoiceQuery query)
    {
        DomainException exception = await Assert.ThrowsAsync<DomainException>(
            () => _messenger.FindTranscriptAsync(query, CancellationToken.None).AsTask());
        Assert.Equal(expectedCode, exception.Code);
    }
}
