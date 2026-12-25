using AgentCommunication.Domain.Messages;
using AgentCommunication.Host.Tests.Features.Claims.Mocks;
using AgentCommunication.Protocol.Agents;
using AgentCommunication.Telegram;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Delivery;

public sealed class LetterRenewalTests : IAsyncLifetime
{
    private const string Chat = "chat-1";
    private const string TaskText = "#задача Полагодити вхід";
    private const string EditedText = "#задача Полагодити вихід";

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

    [Theory(DisplayName = "Відредагована непрочитана задача приходить один раз у новій редакції: і з події, і після розриву")]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Edit_WhenTaskIsUnread(bool isLive)
    {
        GroupMessage task = await PublishTaskAsync();
        GroupMessage edited = BuildEdited(task, EditedText);
        _sandbox.Group.ReplaceMessage(edited);

        await PublishChangeAsync(isLive, GroupEventKind.Edited, edited);
        // Запізніла перша редакція не має повернути старого тексту.
        await _sandbox.PublishAsync(task, _token);
        IReadOnlyList<InboxMessage> received = await _sandbox.ReadAsync(Chat, _token);

        InboxMessage message = Assert.Single(received);
        Assert.Equal(edited, message.Message);
    }

    [Theory(DisplayName = "Видалена непрочитана задача зникає: і з події, і після розриву")]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Delete_WhenTaskIsUnread(bool isLive)
    {
        GroupMessage task = await PublishTaskAsync();
        _sandbox.Group.Delete(task);
        _sandbox.Group.AddMessage(FakeGroup.ColleagueId, "Звичайна розмова");

        await PublishChangeAsync(isLive, GroupEventKind.Deleted, task);
        IReadOnlyList<InboxMessage> received = await _sandbox.ReadAsync(Chat, _token);

        Assert.Empty(received);
    }

    [Fact(DisplayName = "Задача, що після редагування перестала бути задачею, зникає")]
    public async Task Edit_WhenTagIsRemoved()
    {
        GroupMessage task = await PublishTaskAsync();
        GroupMessage edited = BuildEdited(task, "Уже не треба");

        await _sandbox.PublishAsync(GroupEventKind.Edited, edited, _token);
        IReadOnlyList<InboxMessage> received = await _sandbox.ReadAsync(Chat, _token);

        Assert.Empty(received);
    }

    [Fact(DisplayName = "Непрочитана відповідь після редагування приходить тому самому чатові з новим текстом")]
    public async Task Edit_WhenReplyIsUnread()
    {
        SubmitClaimResult claim = await _sandbox.SubmitAsync(Chat, "src", _token);
        GroupMessage reply = _sandbox.Group.AddReply(FakeGroup.ColleagueId, "Чи жива?", claim.ClaimId);
        GroupMessage edited = BuildEdited(reply, "Уже не питаю");
        await _sandbox.PublishAsync(reply, _token);

        await _sandbox.PublishAsync(GroupEventKind.Edited, edited, _token);
        IReadOnlyList<InboxMessage> received = await _sandbox.ReadAsync(Chat, _token);

        InboxMessage message = Assert.Single(received);
        Assert.Equal(InboxMessageKind.ReplyToClaim, message.Kind);
        Assert.Equal(edited, message.Message);
    }

    private static GroupMessage BuildEdited(GroupMessage message, string text)
    {
        return message with { Text = text, EditedAt = message.SentAt };
    }

    private async ValueTask<GroupMessage> PublishTaskAsync()
    {
        GroupMessage task = _sandbox.Group.AddMessage(FakeGroup.OwnerId, TaskText);
        await _sandbox.PublishAsync(task, _token);
        return task;
    }

    private async ValueTask PublishChangeAsync(bool isLive, GroupEventKind kind, GroupMessage message)
    {
        if (isLive)
        {
            await _sandbox.PublishAsync(kind, message, _token);
        }
        else
        {
            await _sandbox.RestoreConnectionAsync(_token);
        }
    }
}
