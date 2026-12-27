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

    [Theory(DisplayName = "Чужу задачу видалено, а відповідь на неї сама є задачею: лист лишається, тільки вже без чужої")]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Delete_WhenAnswerIsTask(bool isLive)
    {
        GroupMessage task = GetTask();
        GroupMessage answer = await PublishAnswerAsync(task, "#task Додай, але без архівів");
        _sandbox.Group.Delete(task);

        await PublishChangeAsync(isLive, GroupEventKind.Deleted, task);
        IReadOnlyList<InboxMessage> received = await _sandbox.ReadAsync(Chat, _token);

        InboxMessage message = Assert.Single(received);
        Assert.Equal(answer, message.Message);
        Assert.True(message.IsFromOwner);
        Assert.Null(message.AnsweredTask);
    }

    [Theory(DisplayName = "Відповідь власника видалено: непрочитана чужа задача знову просто чужа, навіть якщо відповідь редагували")]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Delete_WhenAnswerIsDeleted(bool isLive)
    {
        GroupMessage task = GetTask();
        GroupMessage consent = await PublishConsentAsync(task);
        GroupMessage edited = consent with { Text = "додай усе", EditedAt = _sandbox.Clock.GetUtcNow() };
        _sandbox.Group.ReplaceMessage(edited);
        await _sandbox.PublishAsync(GroupEventKind.Edited, edited, _token);
        await DeleteAnswerAsync(isLive, edited);

        IReadOnlyList<InboxMessage> received = await _sandbox.ReadAsync(Chat, _token);

        InboxMessage message = Assert.Single(received);
        Assert.Equal(task, message.Message);
        Assert.Equal(InboxMessageKind.Task, message.Kind);
        Assert.False(message.IsFromOwner);
        Assert.Null(message.AnsweredTask);
    }

    [Theory(DisplayName = "Відповідь видалено, а чужу задачу вже прочитано або її адресовано іншим: удруге вона не приходить")]
    [InlineData(true, MessageAddressee.None)]
    [InlineData(false, MessageAddressee.Other)]
    public async Task Delete_WhenTaskIsNotNeeded(bool isTaskRead, MessageAddressee addressee)
    {
        GroupMessage task = GetTask() with { Addressee = addressee, EditedAt = _sandbox.Clock.GetUtcNow() };
        if (isTaskRead)
        {
            await _sandbox.ReadAsync(Chat, _token);
        }

        GroupMessage consent = await PublishConsentAsync(GetTask());
        _sandbox.Group.ReplaceMessage(task);
        await _sandbox.PublishAsync(GroupEventKind.Edited, task, _token);
        await DeleteAnswerAsync(isLive: true, consent);
        IReadOnlyList<InboxMessage> received = await _sandbox.ReadAsync(Chat, _token);

        Assert.Empty(received);
    }

    [Fact(DisplayName = "Одну з двох відповідей видалено: друга лишається єдиним листом про задачу")]
    public async Task Delete_WhenOtherAnswerRemains()
    {
        GroupMessage task = GetTask();
        GroupMessage first = await PublishConsentAsync(task);
        GroupMessage second = await PublishAnswerAsync(task, "у теку web");
        await DeleteAnswerAsync(isLive: true, first);

        IReadOnlyList<InboxMessage> received = await _sandbox.ReadAsync(Chat, _token);

        InboxMessage message = Assert.Single(received);
        Assert.Equal(second, message.Message);
        Assert.Equal(task, message.AnsweredTask);
    }

    private GroupMessage GetTask()
    {
        return _task ?? throw new InvalidOperationException("The task is published in InitializeAsync.");
    }

    private ValueTask<GroupMessage> PublishConsentAsync(GroupMessage task)
    {
        return PublishAnswerAsync(task, "додай");
    }

    private async ValueTask<GroupMessage> PublishAnswerAsync(GroupMessage task, string text)
    {
        GroupMessage answer = _sandbox.Group.AddReply(FakeGroup.OwnerId, text, task.Id);
        await _sandbox.PublishAsync(answer, _token);
        return answer;
    }

    // Наступне повідомлення доводить історії, що відповідь саме видалено, а не ще не прочитано.
    private async ValueTask DeleteAnswerAsync(bool isLive, GroupMessage answer)
    {
        _sandbox.Group.Delete(answer);
        _sandbox.Group.AddMessage(FakeGroup.ColleagueId, "Звичайна розмова");
        await PublishChangeAsync(isLive, GroupEventKind.Deleted, answer);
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
