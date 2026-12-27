using AgentCommunication.Domain.Errors;
using AgentCommunication.Domain.Messages;
using AgentCommunication.Telegram.Connection;
using AgentCommunication.Telegram.Gateway;
using AgentCommunication.Telegram.Messaging;
using AgentCommunication.Telegram.Notices;
using AgentCommunication.Telegram.Resources;
using AgentCommunication.Telegram.Tests.Mocks;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using TL;
using Xunit;

namespace AgentCommunication.Telegram.Tests.Messaging;

public sealed class ImageSendingTests
{
    private const long PreviousId = 10;
    private const long DeliveredId = 12;
    private const string Caption = "Макет вікна";

    private readonly ITelegramGateway _gateway = Substitute.For<ITelegramGateway>();
    private readonly IGroupWhitelist _whitelist = Substitute.For<IGroupWhitelist>();
    private readonly ISendQuota _quota = Substitute.For<ISendQuota>();
    private readonly GatewayHolder _holder = new();
    private readonly UploadedImage _uploaded = new() { Media = new InputMediaUploadedPhoto() };
    private readonly MessageSender _sender;

    public ImageSendingTests()
    {
        _gateway.AccountId.Returns(ImageSamples.AccountId);
        _gateway.UploadImageAsync(Arg.Any<OutgoingImage>(), Arg.Any<CancellationToken>()).Returns(_uploaded);
        _whitelist.IsAllowed(ImageSamples.GroupId).Returns(true);
        _holder.SetCurrent(_gateway);
        SetHistory(ImageSamples.BuildMessage(PreviousId, AttachmentKind.Image));
        DeliveryChecker checker = new(_holder, new HistoryReader(), new InstantTimeProvider());
        _sender = new(_holder, _whitelist, _quota, checker);
    }

    [Fact(DisplayName = "Байти передаються до списання ліміту, а підпис має позначку агента")]
    public async Task SendAsync_WhenImage()
    {
        GroupMessage sent = ImageSamples.BuildMessage(DeliveredId, AttachmentKind.Image);
        string? sentText = null;
        _gateway.SendImageAsync(Arg.Any<OutgoingMessage>(), _uploaded, Arg.Any<CancellationToken>()).Returns(call =>
        {
            OutgoingMessage outgoing = call.Arg<OutgoingMessage>();
            sentText = outgoing.Text;
            return sent;
        });

        GroupMessage result = await SendAsync(Caption);

        Assert.Same(sent, result);
        Assert.Equal(ImageSamples.MarkedCaption, sentText);
        Received.InOrder(() =>
        {
            _gateway.UploadImageAsync(Arg.Any<OutgoingImage>(), Arg.Any<CancellationToken>());
            _quota.CheckAndAddAsync(ImageSamples.GroupId, Arg.Any<CancellationToken>());
            _gateway.SendImageAsync(Arg.Any<OutgoingMessage>(), _uploaded, Arg.Any<CancellationToken>());
        });
        await _gateway.DidNotReceiveWithAnyArgs().SendAsync(Arg.Any<OutgoingMessage>(), default);
    }

    [Fact(DisplayName = "Байти не передалися: звичайна помилка зв'язку, ліміт цілий, доля повідомлення відома")]
    public async Task SendAsync_WhenUploadFails()
    {
        GatewayException failure = new(GatewayFailure.Unavailable, NoticeCode.NoConnection);
        _gateway.UploadImageAsync(Arg.Any<OutgoingImage>(), Arg.Any<CancellationToken>()).ThrowsAsync(failure);

        DomainException exception = await Assert.ThrowsAsync<DomainException>(() => SendAsync(Caption));

        Assert.Equal(ErrorCode.NotConnected, exception.Code);
        await AssertNothingSentAsync();
    }

    [Fact(DisplayName = "Група поза білим списком: байти до Telegram не йдуть")]
    public async Task SendAsync_WhenGroupIsNotAllowed()
    {
        _whitelist.IsAllowed(ImageSamples.GroupId).Returns(false);

        DomainException exception = await Assert.ThrowsAsync<DomainException>(() => SendAsync(Caption));

        Assert.Equal(ErrorCode.GroupNotAllowed, exception.Code);
        await AssertNotUploadedAsync();
        await AssertNothingSentAsync();
    }

    [Fact(DisplayName = "Групу відв'язали, поки передавалися байти: повідомлення не надсилається")]
    public async Task SendAsync_WhenGroupIsRemovedDuringUpload()
    {
        _gateway.UploadImageAsync(Arg.Any<OutgoingImage>(), Arg.Any<CancellationToken>()).Returns(_ =>
        {
            _whitelist.IsAllowed(ImageSamples.GroupId).Returns(false);
            return _uploaded;
        });

        DomainException exception = await Assert.ThrowsAsync<DomainException>(() => SendAsync(Caption));

        Assert.Equal(ErrorCode.GroupNotAllowed, exception.Code);
        await AssertNothingSentAsync();
    }

    [Fact(DisplayName = "З'єднання змінилося, поки передавалися байти: зрозуміла помилка, ліміт цілий")]
    public async Task SendAsync_WhenConnectionChangesDuringUpload()
    {
        ITelegramGateway newGateway = Substitute.For<ITelegramGateway>();
        _gateway.UploadImageAsync(Arg.Any<OutgoingImage>(), Arg.Any<CancellationToken>()).Returns(_ =>
        {
            _holder.SetCurrent(newGateway);
            return _uploaded;
        });

        DomainException exception = await Assert.ThrowsAsync<DomainException>(() => SendAsync(Caption));

        Assert.Equal(ErrorCode.NotConnected, exception.Code);
        Assert.Equal(Texts.UploadOutdated, exception.Message);
        await AssertNothingSentAsync();
        await newGateway.DidNotReceiveWithAnyArgs().SendImageAsync(Arg.Any<OutgoingMessage>(), _uploaded, default);
    }

    [Theory(DisplayName = "Пауза чи вичерпаний ліміт: байти до Telegram не йдуть")]
    [InlineData(ErrorCode.Paused)]
    [InlineData(ErrorCode.LimitReached)]
    public async Task SendAsync_WhenQuotaRefuses(ErrorCode code)
    {
        DomainException refusal = new(code, "refused");
        _quota.When(x => x.CheckCanSend(ImageSamples.GroupId)).Throw(refusal);

        DomainException exception = await Assert.ThrowsAsync<DomainException>(() => SendAsync(Caption));

        Assert.Same(refusal, exception);
        await AssertNotUploadedAsync();
        await AssertNothingSentAsync();
    }

    [Theory(DisplayName = "Довжина підпису рахується разом із позначкою; задовгий відхиляється до будь-якої мережі")]
    [InlineData(0, true)]
    [InlineData(1, false)]
    public async Task SendAsync_WhenCaptionIsNearLimit(int extraLength, bool isAccepted)
    {
        string prefix = $"{AgentMark.Value} ";
        int length = AttachmentLimits.MaximumCaptionLength - prefix.Length + extraLength;
        string caption = new('a', length);

        Exception? failure = await Record.ExceptionAsync(() => SendAsync(caption));

        int expectedUploads = isAccepted ? 1 : 0;
        ErrorCode? code = FindCode(failure);
        ErrorCode? expectedCode = isAccepted ? null : ErrorCode.InvalidInput;
        Assert.Equal(expectedCode, code);
        await _gateway.ReceivedWithAnyArgs(expectedUploads).UploadImageAsync(Arg.Any<OutgoingImage>(), default);
    }

    [Fact(DisplayName = "Завелике зображення відхиляється до будь-якої мережі")]
    public async Task SendAsync_WhenImageIsTooLarge()
    {
        byte[] content = new byte[AttachmentLimits.MaximumBytes + 1];
        OutgoingMessage message = ImageSamples.BuildOutgoing(Caption);
        OutgoingImage image = ImageSamples.BuildImage(content);

        DomainException exception = await Assert.ThrowsAsync<DomainException>(
            () => _sender.UploadImageAsync(message, image, CancellationToken.None).AsTask());

        Assert.Equal(ErrorCode.InvalidInput, exception.Code);
        await AssertNotUploadedAsync();
    }

    [Theory(DisplayName = "Відповіді не було: своїм є лише повідомлення із зображенням, а не такий самий текст")]
    [InlineData(AttachmentKind.Image, null)]
    [InlineData(AttachmentKind.None, ErrorCode.DeliveryUnknown)]
    [InlineData(AttachmentKind.Other, ErrorCode.DeliveryUnknown)]
    public async Task SendAsync_WhenAnswerIsLost(AttachmentKind foundKind, ErrorCode? expectedCode)
    {
        GatewayException failure = new(GatewayFailure.Unavailable, NoticeCode.NoConnection);
        _gateway.SendImageAsync(Arg.Any<OutgoingMessage>(), _uploaded, Arg.Any<CancellationToken>()).ThrowsAsync(failure);
        GroupMessage found = ImageSamples.BuildMessage(DeliveredId, foundKind);
        _quota.CheckAndAddAsync(ImageSamples.GroupId, Arg.Any<CancellationToken>()).Returns(_ =>
        {
            SetHistory(ImageSamples.BuildMessage(PreviousId, AttachmentKind.Image), found);
            return ValueTask.CompletedTask;
        });

        Exception? exception = await Record.ExceptionAsync(() => SendAsync(Caption));

        ErrorCode? code = FindCode(exception);
        Assert.Equal(expectedCode, code);
        await _gateway.ReceivedWithAnyArgs(1).SendImageAsync(Arg.Any<OutgoingMessage>(), _uploaded, default);
    }

    private static ErrorCode? FindCode(Exception? failure) => failure is DomainException refusal ? refusal.Code : null;

    private async Task<GroupMessage> SendAsync(string caption)
    {
        byte[] content = [1, 2, 3];
        OutgoingMessage message = ImageSamples.BuildOutgoing(caption);
        OutgoingImage image = ImageSamples.BuildImage(content);

        IUploadedImage uploaded = await _sender.UploadImageAsync(message, image, CancellationToken.None);
        OutgoingMessage illustrated = message with { Image = uploaded };
        return await _sender.SendAsync(illustrated, CancellationToken.None);
    }

    private Task AssertNotUploadedAsync() =>
        _gateway.DidNotReceiveWithAnyArgs().UploadImageAsync(Arg.Any<OutgoingImage>(), default).AsTask();

    private async Task AssertNothingSentAsync()
    {
        await _quota.DidNotReceiveWithAnyArgs().CheckAndAddAsync(default, default);
        await _gateway.DidNotReceiveWithAnyArgs().SendImageAsync(Arg.Any<OutgoingMessage>(), _uploaded, default);
    }

    private void SetHistory(params GroupMessage[] messages)
    {
        HistoryPage page = new()
        {
            Messages = messages,
            NewestId = messages[^1].Id,
            OldestId = messages[0].Id,
            OldestAt = messages[0].SentAt,
        };
        _gateway.ReadHistoryPageAsync(Arg.Any<HistoryPageQuery>(), Arg.Any<CancellationToken>()).Returns(page);
    }
}
