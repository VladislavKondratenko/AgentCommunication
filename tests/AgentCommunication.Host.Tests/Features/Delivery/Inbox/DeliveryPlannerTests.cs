using AgentCommunication.Domain.Messages;
using AgentCommunication.Host.Features.Claims;
using AgentCommunication.Host.Features.Delivery.Inbox;
using AgentCommunication.Protocol.Agents;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Delivery.Inbox;

public sealed class DeliveryPlannerTests
{
    private const long GroupId = -100;
    private const long FirstId = 1;
    private const long SecondId = 2;
    private const long ThirdId = 3;
    private const string Early = "early";
    private const string Late = "late";

    private readonly FakeTimeProvider _time = new();
    private readonly ReachableChats _reachableChats;
    private readonly DeliveryPlanner _planner;

    public DeliveryPlannerTests()
    {
        _reachableChats = new(_time);
        LetterRecipientFinder recipientFinder = new(_reachableChats, _time);
        IOrchestratorLetterFilter letterFilter = Substitute.For<IOrchestratorLetterFilter>();
        letterFilter.RemoveUnneeded(Arg.Any<DeliveryState>(), GroupId).Returns(call => call.Arg<DeliveryState>());
        _planner = new(_reachableChats, recipientFinder, letterFilter, _time);
    }

    [Fact(DisplayName = "Перша задача — чатові, що звертався останнім, друга — іншому, третя лишається в черзі")]
    public void AssignTasks_WhenTasksOutnumberChats()
    {
        string?[] expected = [Late, Early, null];
        OpenChats();
        DeliveryState state = BuildState(BuildTask(ThirdId), BuildTask(SecondId), BuildTask(FirstId));

        DeliveryState assigned = _planner.AssignTasks(state);
        DeliveryState repeated = _planner.AssignTasks(assigned);

        IEnumerable<string?> recipients = assigned.Letters.OrderBy(x => x.Content.Message.Id).Select(x => x.SessionId);
        Assert.Equal(expected, recipients);
        Assert.Same(assigned, repeated);
    }

    [Fact(DisplayName = "Ніхто не досяжний: задача лишається в черзі без змін стану")]
    public void AssignTasks_WhenNobodyIsReachable()
    {
        DeliveryState state = BuildState(BuildTask(FirstId));

        DeliveryState assigned = _planner.AssignTasks(state);

        Assert.Same(state, assigned);
    }

    [Fact(DisplayName = "Канал адресата зник: задача переходить іншому, і старий адресат її вже не читає")]
    public void AssignTasks_WhenRecipientDisappears()
    {
        OpenChats();
        DeliveryState queued = BuildState(BuildTask(FirstId));
        DeliveryState state = _planner.AssignTasks(queued);
        AgentChat gone = BuildChat(Late);
        _reachableChats.UpdateLink(gone, null);

        DeliveryState reassigned = _planner.AssignTasks(state);
        IReadOnlyList<Letter> forGone = _planner.FindLetters(reassigned, gone);

        Letter letter = Assert.Single(reassigned.Letters);
        Assert.Equal(Early, letter.SessionId);
        Assert.Empty(forGone);
    }

    [Fact(DisplayName = "Відповідь, адресована недосяжному чатові, іншому не призначається й не показується")]
    public void AssignTasks_WhenLetterIsReply()
    {
        OpenChats();
        Letter reply = BuildLetter(FirstId, InboxMessageKind.ReplyToClaim) with { SessionId = "gone" };
        DeliveryState state = BuildState(reply);

        DeliveryState assigned = _planner.AssignTasks(state);
        IReadOnlyList<Letter> forOther = _planner.FindLetters(assigned, BuildChat(Late));

        Assert.Same(state, assigned);
        Assert.Empty(forOther);
    }

    [Theory(DisplayName = "Задачу досяжного чату інший може забрати лише після 10 хвилин")]
    [InlineData(600, false)]
    [InlineData(601, true)]
    public void FindLetters_WhenRecipientIsReachable(int ageSeconds, bool isAvailable)
    {
        TimeSpan age = TimeSpan.FromSeconds(ageSeconds);
        OpenChats();
        DeliveryState queued = BuildState(BuildTask(FirstId));
        DeliveryState state = _planner.AssignTasks(queued);
        _time.Advance(age);

        IReadOnlyList<Letter> forOther = _planner.FindLetters(state, BuildChat(Early));
        IReadOnlyList<Letter> forRecipient = _planner.FindLetters(state, BuildChat(Late));

        bool hasTask = forOther.Count > 0;
        Assert.Equal(isAvailable, hasTask);
        Assert.Single(forRecipient);
    }

    [Fact(DisplayName = "Відредагована задача лишається в чату, якому її призначено")]
    public void PlaceBatch_WhenAssignedTaskIsEdited()
    {
        const string newText = "#задача Інша";
        OpenChats();
        Letter task = BuildTask(FirstId);
        DeliveryState state = _planner.AssignTasks(BuildState(task));
        LetterBatch batch = BuildEdit(task, newText);

        DeliveryState renewed = _planner.PlaceBatch(state, batch);

        Letter letter = Assert.Single(renewed.Letters);
        Assert.Equal(Late, letter.SessionId);
        Assert.Equal(newText, letter.Content.Message.Text);
    }

    [Fact(DisplayName = "Власник відповів на чужу задачу: її власний лист зникає, решта листів групи лишається (X58)")]
    public void PlaceBatch_WhenOwnerAnswersTask()
    {
        Letter task = BuildTask(FirstId);
        Letter otherTask = BuildTask(SecondId);
        Letter answer = BuildTask(ThirdId);
        InboxMessage content = answer.Content with { AnsweredTask = task.Content.Message };
        Letter consent = answer with { Content = content };
        HandledPosition position = new() { GroupId = GroupId, LastMessageId = SecondId };
        DeliveryState state = BuildState(task, otherTask) with { Positions = [position] };
        MessageBatch source = new()
        {
            GroupId = GroupId,
            Kind = MessageBatchKind.Added,
            Messages = [answer.Content.Message],
        };
        LetterBatch batch = new() { Source = source, Letters = [consent] };

        DeliveryState placed = _planner.PlaceBatch(state, batch);

        Letter expected = consent with { HasUnreadTask = true };
        Assert.Equal([otherTask, expected], placed.Letters);
    }

    private static AgentChat BuildChat(string sessionId)
    {
        return new() { SessionId = sessionId, GroupId = GroupId };
    }

    private static DeliveryState BuildState(params Letter[] letters)
    {
        return new() { Letters = letters };
    }

    private LetterBatch BuildEdit(Letter task, string text)
    {
        GroupMessage edited = task.Content.Message with { Text = text, EditedAt = _time.GetUtcNow() };
        InboxMessage editedContent = task.Content with { Message = edited };
        Letter editedLetter = task with { Content = editedContent };
        MessageBatch source = new() { GroupId = GroupId, Kind = MessageBatchKind.Edited, Messages = [edited] };
        return new() { Source = source, Letters = [editedLetter] };
    }

    private Letter BuildTask(long messageId)
    {
        return BuildLetter(messageId, InboxMessageKind.Task);
    }

    private Letter BuildLetter(long messageId, InboxMessageKind kind)
    {
        GroupMessage message = new()
        {
            GroupId = GroupId,
            Id = messageId,
            AuthorId = 1,
            AuthorName = "Owner",
            Text = "#задача Полагодити вхід",
            SentAt = _time.GetUtcNow(),
        };
        InboxMessage content = new() { Kind = kind, Message = message, IsFromOwner = true };
        return new() { GroupId = GroupId, Content = content };
    }

    private void OpenChats()
    {
        TimeSpan pause = TimeSpan.FromSeconds(1);
        OpenChat(Early);
        _time.Advance(pause);
        OpenChat(Late);
    }

    private void OpenChat(string sessionId)
    {
        SessionLink link = new() { Address = sessionId, Token = "token" };
        _reachableChats.UpdateLink(BuildChat(sessionId), link);
    }
}
