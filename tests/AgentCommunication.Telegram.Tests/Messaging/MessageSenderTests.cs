using AgentCommunication.Domain.Errors;
using AgentCommunication.Domain.Messages;
using AgentCommunication.Telegram.Connection;
using AgentCommunication.Telegram.Gateway;
using AgentCommunication.Telegram.Messaging;
using AgentCommunication.Telegram.Notices;
using AgentCommunication.Telegram.Tests.Mocks;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Xunit;

namespace AgentCommunication.Telegram.Tests.Messaging;

public sealed class MessageSenderTests
{
    private const long GroupId = -1000000000042;
    private const long AccountId = 501;
    private const long PreviousId = 10;
    private const string MarkedText = "🤖 Беру X1";
    private const string StyledPart = "X1";

    private readonly ITelegramGateway _gateway = Substitute.For<ITelegramGateway>();
    private readonly IGroupWhitelist _whitelist = Substitute.For<IGroupWhitelist>();
    private readonly ISendQuota _quota = Substitute.For<ISendQuota>();
    private readonly GatewayHolder _holder = new();
    private readonly MessageSender _sender;
    private string? _sentText;
    private MessageSpan? _sentSpan;

    public MessageSenderTests()
    {
        _gateway.AccountId.Returns(AccountId);
        _whitelist.IsAllowed(GroupId).Returns(true);
        _holder.SetCurrent(_gateway);
        SetHistory(BuildMessage(PreviousId, MarkedText));
        DeliveryChecker checker = new(_holder, new HistoryReader(), new InstantTimeProvider());
        _sender = new(_holder, _whitelist, _quota, checker);
    }

    [Theory(DisplayName = "Позначка агента додається, лише якщо її ще немає, а межі виділення зсуваються разом із текстом")]
    [InlineData("Беру X1")]
    [InlineData("  Беру X1\r\n")]
    [InlineData("🤖 Беру X1")]
    public async Task SendAsync_WhenMarkIsMissingOrPresent(string text)
    {
        GroupMessage sent = BuildMessage(PreviousId + 1, MarkedText);
        _gateway.SendAsync(Arg.Any<OutgoingMessage>(), Arg.Any<CancellationToken>()).Returns(call =>
        {
            OutgoingMessage outgoing = call.Arg<OutgoingMessage>();
            _sentText = outgoing.Text;
            _sentSpan = outgoing.Spans.Single();
            return sent;
        });

        MessageSpan span = new()
        {
            Offset = text.IndexOf(StyledPart, StringComparison.Ordinal),
            Length = StyledPart.Length,
            Style = MessageStyle.Bold,
        };
        OutgoingMessage message = BuildOutgoing(text) with { Spans = [span] };

        GroupMessage result = await _sender.SendAsync(message, CancellationToken.None);

        Assert.Same(sent, result);
        Assert.Equal(MarkedText, _sentText);
        Assert.Equal(MarkedText.IndexOf(StyledPart, StringComparison.Ordinal), _sentSpan?.Offset);
        await AssertSentTimesAsync(1);
    }

    [Fact(DisplayName = "Група поза білим списком: ні читання, ні ліміту, ні надсилання")]
    public async Task SendAsync_WhenGroupIsNotAllowed()
    {
        _whitelist.IsAllowed(GroupId).Returns(false);

        DomainException exception = await Assert.ThrowsAsync<DomainException>(SendAsync);

        Assert.Equal(ErrorCode.GroupNotAllowed, exception.Code);
        await _quota.DidNotReceiveWithAnyArgs().CheckAndAddAsync(default, default);
        await _gateway.DidNotReceiveWithAnyArgs().ReadHistoryPageAsync(Arg.Any<HistoryPageQuery>(), default);
        await AssertSentTimesAsync(0);
    }

    [Fact(DisplayName = "Відмова ліміту: повідомлення не надсилається")]
    public async Task SendAsync_WhenQuotaRefuses()
    {
        DomainException refusal = new(ErrorCode.LimitReached, "limit");
        _quota.CheckAndAddAsync(GroupId, Arg.Any<CancellationToken>()).Returns(ValueTask.FromException(refusal));

        DomainException exception = await Assert.ThrowsAsync<DomainException>(SendAsync);

        Assert.Same(refusal, exception);
        await AssertSentTimesAsync(0);
    }

    [Fact(DisplayName = "Відповіді не було, але повідомлення в історії є: повертається воно, повтору немає")]
    public async Task SendAsync_WhenAnswerIsLostAndMessageIsDelivered()
    {
        const long deliveredId = PreviousId + 2;
        SetSendFailure(new(GatewayFailure.Unavailable, NoticeCode.NoConnection));
        _quota.CheckAndAddAsync(GroupId, Arg.Any<CancellationToken>()).Returns(_ =>
        {
            SetHistory(BuildMessage(PreviousId, MarkedText), BuildMessage(deliveredId, MarkedText));
            return ValueTask.CompletedTask;
        });

        GroupMessage result = await _sender.SendAsync(BuildOutgoing(MarkedText), CancellationToken.None);

        Assert.Equal(deliveredId, result.Id);
        await AssertSentTimesAsync(1);
    }

    [Theory(DisplayName = "Анонімний адміністратор: своє повідомлення впізнається за ознакою вихідного, чуже — ні")]
    [InlineData(true)]
    [InlineData(false)]
    public async Task SendAsync_WhenAuthorIsAnonymous(bool isOutgoing)
    {
        const long deliveredId = PreviousId + 2;
        GroupMessage anonymous = BuildMessage(deliveredId, MarkedText) with { AuthorId = GroupId };
        long[] outgoingIds = isOutgoing ? [deliveredId] : [];
        SetSendFailure(new(GatewayFailure.Unavailable, NoticeCode.NoConnection));
        GroupMessage previous = BuildMessage(PreviousId, MarkedText);
        HistoryPage page = BuildPage(previous, anonymous) with { OutgoingIds = outgoingIds, NewestId = PreviousId };
        SetPage(page);

        Exception? failure = await Record.ExceptionAsync(SendAsync);

        bool isRecognized = failure is null;
        Assert.Equal(isOutgoing, isRecognized);
        await AssertSentTimesAsync(1);
    }

    [Fact(DisplayName = "Відповіді не було, а в історії лише давній такий самий текст: доставка невідома, повтору немає")]
    public async Task SendAsync_WhenAnswerIsLostAndMessageIsMissing()
    {
        SetSendFailure(new(GatewayFailure.Unavailable, NoticeCode.NoConnection));

        DomainException exception = await Assert.ThrowsAsync<DomainException>(SendAsync);

        Assert.Equal(ErrorCode.DeliveryUnknown, exception.Code);
        await AssertSentTimesAsync(1);
    }

    [Fact(DisplayName = "Telegram просить зачекати: відмова з часом замість мовчазного очікування")]
    public async Task SendAsync_WhenFloodWaitIsLong()
    {
        const string seconds = "340";
        GatewayException flood = new(GatewayFailure.Flood, NoticeCode.FloodWait) { Detail = seconds };
        SetSendFailure(flood);

        DomainException exception = await Assert.ThrowsAsync<DomainException>(SendAsync);

        Assert.Equal(ErrorCode.TelegramFailed, exception.Code);
        Assert.Contains(seconds, exception.Message, StringComparison.Ordinal);
        await AssertSentTimesAsync(1);
    }

    [Fact(DisplayName = "Без з'єднання ліміт не витрачається")]
    public async Task SendAsync_WhenNotConnected()
    {
        _holder.ClearCurrent();

        DomainException exception = await Assert.ThrowsAsync<DomainException>(SendAsync);

        Assert.Equal(ErrorCode.NotConnected, exception.Code);
        await _quota.DidNotReceiveWithAnyArgs().CheckAndAddAsync(default, default);
    }

    private static OutgoingMessage BuildOutgoing(string text) => new() { GroupId = GroupId, Text = text };

    private static GroupMessage BuildMessage(long id, string text)
    {
        return new()
        {
            GroupId = GroupId,
            Id = id,
            AuthorId = AccountId,
            AuthorName = "Olena",
            Text = text,
            SentAt = DateTimeOffset.UnixEpoch,
        };
    }

    private static HistoryPage BuildPage(params GroupMessage[] messages)
    {
        return new()
        {
            Messages = messages,
            NewestId = messages[^1].Id,
            OldestId = messages[0].Id,
            OldestAt = messages[0].SentAt,
        };
    }

    private Task SendAsync() => _sender.SendAsync(BuildOutgoing(MarkedText), CancellationToken.None).AsTask();

    private Task AssertSentTimesAsync(int count) =>
        _gateway.Received(count).SendAsync(Arg.Any<OutgoingMessage>(), Arg.Any<CancellationToken>()).AsTask();

    private void SetSendFailure(GatewayException failure)
    {
        _gateway.SendAsync(Arg.Any<OutgoingMessage>(), Arg.Any<CancellationToken>()).ThrowsAsync(failure);
    }

    private void SetHistory(params GroupMessage[] messages)
    {
        SetPage(BuildPage(messages));
    }

    private void SetPage(HistoryPage page)
    {
        _gateway.ReadHistoryPageAsync(Arg.Any<HistoryPageQuery>(), Arg.Any<CancellationToken>()).Returns(page);
    }
}
