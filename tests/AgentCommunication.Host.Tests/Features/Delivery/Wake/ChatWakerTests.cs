using AgentCommunication.Domain.Messages;
using AgentCommunication.Host.Features.Delivery.Inbox;
using AgentCommunication.Host.Features.Delivery.Wake;
using AgentCommunication.Host.Tests.Features.Claims.Mocks;
using AgentCommunication.Host.Tests.Features.Delivery.Mocks;
using AgentCommunication.Protocol.Agents;
using Microsoft.Extensions.Logging;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Delivery.Wake;

public sealed class ChatWakerTests : IAsyncLifetime
{
    private const string Chat = "chat-1";
    private const string OtherChat = "chat-2";

    private readonly HostSandbox _sandbox = new();
    private readonly CancellationToken _token = CancellationToken.None;

    public async Task InitializeAsync()
    {
        await _sandbox.ReadMissedAsync(_token);
    }

    public Task DisposeAsync()
    {
        _sandbox.Dispose();
        return Task.CompletedTask;
    }

    [Fact(DisplayName = "Про лист — один сигнал: з ідентифікатором, але без тексту з групи; сам лист лишається у скриньці")]
    public async Task Wake_WhenTaskArrives()
    {
        await _sandbox.OpenChatAsync(Chat, _token);
        GroupMessage task = await PublishTaskAsync();
        string expectedStart = $"agentcomm: у групі проєкту є нове для цього чату (повідомлення {task.Id}).";

        await _sandbox.SendSignalsAsync(_token);
        await _sandbox.SendSignalsAsync(_token);
        IReadOnlyList<InboxMessage> received = await _sandbox.OpenChatAsync(Chat, _token);

        SentSignal signal = Assert.Single(_sandbox.Messenger.Sent);
        Assert.Equal(Chat, signal.Address);
        Assert.StartsWith(expectedStart, signal.Text, StringComparison.Ordinal);
        Assert.DoesNotContain(task.Text, signal.Text, StringComparison.Ordinal);
        Assert.Single(received);
    }

    [Fact(DisplayName = "Кілька листів одному чатові — один сигнал з усіма ідентифікаторами, про новий лист — окремий")]
    public async Task Wake_WhenSeveralLetters()
    {
        SubmitClaimResult claim = await _sandbox.SubmitAsync(Chat, "src", _token);
        await _sandbox.OpenChatAsync(Chat, _token);
        GroupMessage first = await PublishReplyAsync(claim.ClaimId);
        GroupMessage second = await PublishReplyAsync(claim.ClaimId);
        await _sandbox.SendSignalsAsync(_token);
        GroupMessage third = await PublishReplyAsync(claim.ClaimId);

        await _sandbox.SendSignalsAsync(_token);

        string firstIds = $"(повідомлення {first.Id}, {second.Id})";
        string secondIds = $"(повідомлення {third.Id})";
        Assert.Collection(
            _sandbox.Messenger.Sent,
            x => Assert.Contains(firstIds, x.Text, StringComparison.Ordinal),
            x => Assert.Contains(secondIds, x.Text, StringComparison.Ordinal));
    }

    [Fact(DisplayName = "Дві задачі поспіль будять два чати, кожен отримує свою")]
    public async Task Wake_WhenTwoTasks()
    {
        await _sandbox.OpenChatAsync(Chat, _token);
        await _sandbox.OpenChatAsync(OtherChat, _token);
        await PublishTaskAsync();
        await PublishTaskAsync();

        await _sandbox.SendSignalsAsync(_token);
        IReadOnlyList<InboxMessage> first = await _sandbox.OpenChatAsync(Chat, _token);
        IReadOnlyList<InboxMessage> second = await _sandbox.OpenChatAsync(OtherChat, _token);

        IEnumerable<string> addresses = _sandbox.Messenger.Sent.Select(x => x.Address);
        Assert.Equal([Chat, OtherChat], addresses);
        Assert.Single(first);
        Assert.Single(second);
    }

    [Fact(DisplayName = "Чат, що сам прочитав лист, сигналу не отримує")]
    public async Task Wake_WhenLetterIsRead()
    {
        await PublishTaskAsync();
        await _sandbox.OpenChatAsync(Chat, _token);

        await _sandbox.SendSignalsAsync(_token);

        Assert.Empty(_sandbox.Messenger.Sent);
    }

    [Fact(DisplayName = "Чат закрито: його канал прибрано, задачу з наступного проходу отримує інший, у журналі — без помилок")]
    public async Task Wake_WhenChatIsClosed()
    {
        await _sandbox.OpenChatAsync(OtherChat, _token);
        _sandbox.AdvanceTime(TimeSpan.FromMinutes(1));
        await _sandbox.OpenChatAsync(Chat, _token);
        _sandbox.Messenger.ClosedAddresses.Add(Chat);
        await PublishTaskAsync();
        Task change = _sandbox.GetService<IReachableChats>().GetNextChange();

        await _sandbox.SendSignalsAsync(_token);
        bool isPublished = change.IsCompleted;
        await _sandbox.SendSignalsAsync(_token);

        SentSignal signal = Assert.Single(_sandbox.Messenger.Sent);
        Assert.Equal(OtherChat, signal.Address);
        Assert.True(isPublished);
        Assert.All(_sandbox.Log.Levels, x => Assert.Equal(LogLevel.Debug, x));
    }

    [Fact(DisplayName = "Чат відкрили знову з новим каналом: про непрочитаний лист сигналимо ще раз")]
    public async Task Wake_WhenChatIsReopened()
    {
        const string newAddress = "new-address";
        SubmitClaimResult claim = await _sandbox.SubmitAsync(Chat, "src", _token);
        await _sandbox.OpenChatAsync(Chat, _token);
        await PublishReplyAsync(claim.ClaimId);
        await _sandbox.SendSignalsAsync(_token);
        SessionLink link = new() { Address = newAddress, Token = "token" };
        AgentSession reopened = HostSandbox.BuildSession(Chat) with { Link = link };
        await _sandbox.Agents.GetOwnClaimsAsync(reopened, _token);

        await _sandbox.SendSignalsAsync(_token);

        IEnumerable<string> addresses = _sandbox.Messenger.Sent.Select(x => x.Address);
        Assert.Equal([Chat, newAddress], addresses);
    }

    [Fact(DisplayName = "Перевірка каналів прибирає лише закриті чати й нічого не пише")]
    public async Task RemoveClosedChats_KeepsOpenChats()
    {
        IReachableChats reachableChats = _sandbox.GetService<IReachableChats>();
        await _sandbox.OpenChatAsync(Chat, _token);
        await _sandbox.OpenChatAsync(OtherChat, _token);
        _sandbox.Messenger.ClosedAddresses.Add(Chat);

        await _sandbox.GetService<IChatWaker>().RemoveClosedChatsAsync(_token);

        ReachableChat remaining = Assert.Single(reachableChats.GetAll());
        Assert.Equal(OtherChat, remaining.Chat.SessionId);
        Assert.Empty(_sandbox.Messenger.Sent);
    }

    private async ValueTask<GroupMessage> PublishTaskAsync()
    {
        GroupMessage task = _sandbox.Group.AddMessage(FakeGroup.OwnerId, "#задача Полагодити вхід");
        await _sandbox.PublishAsync(task, _token);
        return task;
    }

    private async ValueTask<GroupMessage> PublishReplyAsync(long claimId)
    {
        GroupMessage reply = _sandbox.Group.AddReply(FakeGroup.ColleagueId, "Чи робота ще жива?", claimId);
        await _sandbox.PublishAsync(reply, _token);
        return reply;
    }
}
