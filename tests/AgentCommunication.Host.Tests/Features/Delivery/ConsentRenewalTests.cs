using AgentCommunication.Domain.Messages;
using AgentCommunication.Host.Tests.Features.Claims.Mocks;
using AgentCommunication.Protocol.Agents;
using AgentCommunication.Telegram;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Delivery;

public sealed class ConsentRenewalTests : IAsyncLifetime
{
    private const string Chat = "chat";

    private readonly HostSandbox _sandbox = new();
    private readonly CancellationToken _token = CancellationToken.None;

    private GroupMessage? _task;

    // Перше повідомлення групи — старше за задачу: без нього історія не доводить, що задачу видалено.
    public async Task InitializeAsync()
    {
        _sandbox.Group.AddMessage(FakeGroup.ColleagueId, "Усім привіт");
        await _sandbox.ReadMissedAsync(_token);
        _task = _sandbox.Group.AddMessage(FakeGroup.ColleagueId, "#task Додай ці файли");
        await _sandbox.PublishAsync(_task, _token);
    }

    public Task DisposeAsync()
    {
        _sandbox.Dispose();
        return Task.CompletedTask;
    }

    [Theory(DisplayName = "Чужу задачу видалено: непрочитана згода на неї зникає — і з події, і після розриву")]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Delete_WhenConsentIsUnread(bool isLive)
    {
        GroupMessage task = GetTask();
        await PublishConsentAsync(task);
        _sandbox.Group.Delete(task);

        await PublishChangeAsync(isLive, GroupEventKind.Deleted, task);
        IReadOnlyList<InboxMessage> received = await _sandbox.ReadAsync(Chat, _token);

        Assert.Empty(received);
    }

    [Theory(DisplayName = "Чужу задачу змінено: непрочитана згода несе чинний текст, другого листа немає")]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Edit_WhenConsentIsUnread(bool isLive)
    {
        TimeSpan pause = TimeSpan.FromMinutes(1);
        GroupMessage task = GetTask();
        GroupMessage consent = await PublishConsentAsync(task);
        _sandbox.AdvanceTime(pause);
        GroupMessage edited = task with { Text = "#task Видали ці файли", EditedAt = _sandbox.Clock.GetUtcNow() };
        _sandbox.Group.ReplaceMessage(edited);

        await PublishChangeAsync(isLive, GroupEventKind.Edited, edited);
        IReadOnlyList<InboxMessage> received = await _sandbox.ReadAsync(Chat, _token);

        InboxMessage message = Assert.Single(received);
        Assert.Equal(consent, message.Message);
        Assert.Equal(edited, message.AnsweredTask);
    }

    [Fact(DisplayName = "Задача вийшла за вікно історії, а згода ще ні: це не видалення, згода лишається")]
    public async Task Consent_WhenTaskLeavesHistory()
    {
        TimeSpan beforeConsent = TimeSpan.FromDays(20);
        TimeSpan afterConsent = TimeSpan.FromDays(15);
        _sandbox.AdvanceTime(beforeConsent);
        GroupMessage consent = await PublishConsentAsync(GetTask());
        _sandbox.AdvanceTime(afterConsent);
        _sandbox.Group.AddMessage(FakeGroup.ColleagueId, "Звичайна розмова");

        await _sandbox.RestoreConnectionAsync(_token);
        IReadOnlyList<InboxMessage> received = await _sandbox.ReadAsync(Chat, _token);

        InboxMessage message = Assert.Single(received);
        Assert.Equal(consent, message.Message);
    }

    private GroupMessage GetTask()
    {
        return _task ?? throw new InvalidOperationException("The task is published in InitializeAsync.");
    }

    private async ValueTask<GroupMessage> PublishConsentAsync(GroupMessage task)
    {
        GroupMessage consent = _sandbox.Group.AddReply(FakeGroup.OwnerId, "додай", task.Id);
        await _sandbox.PublishAsync(consent, _token);
        return consent;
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
