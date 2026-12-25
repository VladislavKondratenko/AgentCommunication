using AgentCommunication.Domain.Connection;
using AgentCommunication.Domain.Errors;
using AgentCommunication.Telegram.Connection;
using AgentCommunication.Telegram.Gateway;
using AgentCommunication.Telegram.Messaging;
using AgentCommunication.Telegram.Notices;
using AgentCommunication.Telegram.Tests.Mocks;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Xunit;

namespace AgentCommunication.Telegram.Tests.Messaging;

public sealed class GroupConverterTests
{
    private const long BasicGroupId = -42;
    private const long SupergroupId = -1000000000077;

    private static readonly GroupSummary Supergroup =
        new() { Id = SupergroupId, Title = "Bookstore", MemberCount = 3, IsSupergroup = true };

    private readonly ITelegramGateway _gateway = Substitute.For<ITelegramGateway>();
    private readonly GatewayHolder _holder = new();
    private readonly GroupConverter _converter;

    public GroupConverterTests()
    {
        _holder.SetCurrent(_gateway);
        SetFound(null);
        _converter = new(_holder, new InstantTimeProvider());
    }

    [Fact(DisplayName = "Telegram перетворив групу: повертається супергрупа, зайвих читань немає")]
    public async Task ConvertGroupAsync_WhenTelegramAnswers()
    {
        _gateway.ConvertGroupAsync(BasicGroupId, Arg.Any<CancellationToken>()).Returns(Supergroup);

        GroupSummary result = await _converter.ConvertGroupAsync(BasicGroupId, CancellationToken.None);

        Assert.Same(Supergroup, result);
        await _gateway.DidNotReceiveWithAnyArgs().FindConvertedGroupAsync(default, default);
    }

    [Fact(DisplayName = "Відповідь загубилася, але групу перетворено: супергрупу знайдено читанням, повтору немає")]
    public async Task ConvertGroupAsync_WhenAnswerIsLostAndGroupIsConverted()
    {
        SetFailure(new(GatewayFailure.Unavailable, NoticeCode.NoConnection));
        _gateway.FindConvertedGroupAsync(BasicGroupId, Arg.Any<CancellationToken>()).Returns(null, Supergroup);

        GroupSummary result = await _converter.ConvertGroupAsync(BasicGroupId, CancellationToken.None);

        Assert.Same(Supergroup, result);
        await AssertRequestedOnceAsync();
    }

    [Theory(DisplayName = "Відповідь загубилася, супергрупи не видно або зв'язку немає: чесне «невідомо» без повтору")]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ConvertGroupAsync_WhenOutcomeIsUnknown(bool isReadable)
    {
        GatewayException failure = new(GatewayFailure.Unavailable, NoticeCode.NoConnection);
        SetFailure(failure);
        if (isReadable is false)
        {
            _gateway.FindConvertedGroupAsync(BasicGroupId, Arg.Any<CancellationToken>()).ThrowsAsync(failure);
        }

        DomainException exception = await Assert.ThrowsAsync<DomainException>(ConvertAsync);

        Assert.Equal(ErrorCode.DeliveryUnknown, exception.Code);
        await AssertRequestedOnceAsync();
    }

    [Fact(DisplayName = "Telegram відмовив, бо групу вже перетворено: це успіх")]
    public async Task ConvertGroupAsync_WhenGroupIsAlreadyConverted()
    {
        SetFailure(new(GatewayFailure.Rejected, NoticeCode.GroupUnavailable));
        SetFound(Supergroup);

        GroupSummary result = await _converter.ConvertGroupAsync(BasicGroupId, CancellationToken.None);

        Assert.Same(Supergroup, result);
        await AssertRequestedOnceAsync();
    }

    [Fact(DisplayName = "Немає прав: видно саме цю причину")]
    public async Task ConvertGroupAsync_WhenRightsAreMissing()
    {
        Notice notice = new() { Code = NoticeCode.RightsMissing };
        string? expected = NoticeTextBuilder.BuildText(notice);
        SetFailure(new(GatewayFailure.Rejected, NoticeCode.RightsMissing));

        DomainException exception = await Assert.ThrowsAsync<DomainException>(ConvertAsync);

        Assert.Equal(ErrorCode.TelegramFailed, exception.Code);
        Assert.Equal(expected, exception.Message);
        await AssertRequestedOnceAsync();
    }

    [Fact(DisplayName = "Забагато запитів: відмова з часом очікування, без повтору")]
    public async Task ConvertGroupAsync_WhenFloodWaitIsLong()
    {
        const string seconds = "340";
        GatewayException flood = new(GatewayFailure.Flood, NoticeCode.FloodWait) { Detail = seconds };
        SetFailure(flood);

        DomainException exception = await Assert.ThrowsAsync<DomainException>(ConvertAsync);

        Assert.Equal(ErrorCode.TelegramFailed, exception.Code);
        Assert.Contains(seconds, exception.Message, StringComparison.Ordinal);
        await AssertRequestedOnceAsync();
    }

    [Fact(DisplayName = "Без з'єднання запиту немає, і причина — саме воно")]
    public async Task ConvertGroupAsync_WhenNotConnected()
    {
        _holder.ClearCurrent();

        DomainException exception = await Assert.ThrowsAsync<DomainException>(ConvertAsync);

        Assert.Equal(ErrorCode.NotConnected, exception.Code);
    }

    [Theory(DisplayName = "Супергрупа й чужий вид id до Telegram не доходять")]
    [InlineData(SupergroupId)]
    [InlineData(0)]
    [InlineData(42)]
    public async Task ConvertGroupAsync_WhenGroupIsNotBasic(long groupId)
    {
        DomainException exception = await Assert.ThrowsAsync<DomainException>(
            () => _converter.ConvertGroupAsync(groupId, CancellationToken.None).AsTask());

        Assert.Equal(ErrorCode.InvalidInput, exception.Code);
        await _gateway.DidNotReceiveWithAnyArgs().ConvertGroupAsync(default, default);
    }

    private Task ConvertAsync() => _converter.ConvertGroupAsync(BasicGroupId, CancellationToken.None).AsTask();

    private Task AssertRequestedOnceAsync() =>
        _gateway.Received(1).ConvertGroupAsync(BasicGroupId, Arg.Any<CancellationToken>()).AsTask();

    private void SetFailure(GatewayException failure)
    {
        _gateway.ConvertGroupAsync(BasicGroupId, Arg.Any<CancellationToken>()).ThrowsAsync(failure);
    }

    private void SetFound(GroupSummary? supergroup)
    {
        _gateway.FindConvertedGroupAsync(BasicGroupId, Arg.Any<CancellationToken>()).Returns(supergroup);
    }
}
