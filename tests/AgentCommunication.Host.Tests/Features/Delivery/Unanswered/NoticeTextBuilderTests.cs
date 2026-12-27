using System.Globalization;
using AgentCommunication.Domain.Messages;
using AgentCommunication.Host.Features.Claims;
using AgentCommunication.Host.Features.Delivery.Inbox;
using AgentCommunication.Host.Features.Delivery.Unanswered;
using AgentCommunication.Host.Tests.Features.Claims.Mocks;
using AgentCommunication.Protocol.Agents;
using NSubstitute;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Delivery.Unanswered;

public sealed class NoticeTextBuilderTests : IDisposable
{
    private const string OrchestratorId = "main";
    private const string OtherId = "other";

    private readonly IReachableChats _reachableChats = Substitute.For<IReachableChats>();
    private readonly IChatInbox _inbox = Substitute.For<IChatInbox>();
    private readonly CultureInfo _previousCulture = CultureInfo.CurrentUICulture;

    public void Dispose()
    {
        CultureInfo.CurrentUICulture = _previousCulture;
    }

    [Theory(DisplayName = "Текст називає ймовірну причину: немає чату, чат зайнятий або задача чекає іншу людину")]
    [InlineData(MessageAddressee.None, 0, "⏳ Задачу ще ніхто не взяв: на комп'ютері немає")]
    [InlineData(MessageAddressee.Owner, 0, "⏳ Задачу ще ніхто не взяв: на комп'ютері немає")]
    [InlineData(MessageAddressee.None, 1, "⏳ Задачу ще ніхто не підтвердив")]
    [InlineData(MessageAddressee.Owner, 1, "⏳ Задачу ще ніхто не підтвердив")]
    [InlineData(MessageAddressee.Other, 0, "⏳ На задачу ще ніхто не відповів. Перевірте ім'я після #task")]
    [InlineData(MessageAddressee.Other, 1, "⏳ На задачу ще ніхто не відповів. Перевірте ім'я після #task")]
    public void BuildText_WhenReasonDiffers(MessageAddressee addressee, int chatCount, string expectedStart)
    {
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("uk");

        string text = BuildText(addressee, chatCount);

        Assert.StartsWith(expectedStart, text, StringComparison.Ordinal);
    }

    [Theory(DisplayName = "Ті самі три тексти англійською")]
    [InlineData(MessageAddressee.None, 0, "⏳ Nobody has taken this task yet")]
    [InlineData(MessageAddressee.Owner, 1, "⏳ Nobody has confirmed this task yet")]
    [InlineData(MessageAddressee.Other, 0, "⏳ Nobody has answered this task yet. Check the name after #task")]
    public void BuildText_WhenLanguageIsEnglish(MessageAddressee addressee, int chatCount, string expectedStart)
    {
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en");

        string text = BuildText(addressee, chatCount);

        Assert.StartsWith(expectedStart, text, StringComparison.Ordinal);
    }

    [Theory(DisplayName = "Прочитану задачу не названо такою, що чекає; адресована іншому має свій текст")]
    [InlineData("uk", MessageAddressee.None, "⏳ Задачу ніхто не підтвердив. Якщо скоро нічого не зміниться, надішліть її ще раз.")]
    [InlineData("en", MessageAddressee.Owner, "⏳ Nobody has confirmed this task. If nothing changes soon, send it again.")]
    [InlineData("en", MessageAddressee.Other, "⏳ Nobody has answered this task yet. Check the name after #task")]
    public void BuildText_WhenTaskIsNotInInbox(string language, MessageAddressee addressee, string expectedStart)
    {
        const int chatCount = 1;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(language);
        GroupMessage task = AddTask(addressee, chatCount);
        NoticeTextBuilder builder = new(_reachableChats, _inbox);

        string text = builder.BuildText(task);

        Assert.StartsWith(expectedStart, text, StringComparison.Ordinal);
    }

    [Theory(DisplayName = "Задача чекає на закритого оркестратора — так і сказано")]
    [InlineData("uk", "⏳ Задачу ще ніхто не взяв: чат, що розподіляє роботу, не відкрито. Вона чекає на нього.")]
    [InlineData(
        "en",
        "⏳ Nobody has taken this task yet: the chat that hands out the work is not open. The task is waiting for it.")]
    public void BuildText_WhenOrchestratorIsClosed(string language, string expected)
    {
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(language);

        string text = BuildOrchestratedText(OrchestratorId, isReachable: false);

        Assert.Equal(expected, text);
    }

    [Theory(DisplayName = "Оркестратор на зв'язку або задача належить іншому чатові — про закритого не сказано")]
    [InlineData(OrchestratorId, true)]
    [InlineData(OtherId, false)]
    public void BuildText_WhenOrchestratorIsNotAwaited(string recipientId, bool isReachable)
    {
        const string expected = "⏳ Задачу ще ніхто не підтвердив: чат може бути зайнятий. Вона чекає.";
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("uk");

        string text = BuildOrchestratedText(recipientId, isReachable);

        Assert.Equal(expected, text);
    }

    private string BuildOrchestratedText(string recipientId, bool isReachable)
    {
        const int chatCount = 1;
        AgentChat orchestrator = new() { SessionId = OrchestratorId, GroupId = FakeGroup.GroupId };
        _inbox.FindOrchestrator(FakeGroup.GroupId).Returns(orchestrator);
        _reachableChats.IsReachable(orchestrator).Returns(isReachable);

        GroupMessage task = AddTask(MessageAddressee.None, chatCount);
        SetUnread(task, recipientId);
        NoticeTextBuilder builder = new(_reachableChats, _inbox);
        return builder.BuildText(task);
    }

    private string BuildText(MessageAddressee addressee, int chatCount)
    {
        GroupMessage task = AddTask(addressee, chatCount);
        SetUnread(task, null);
        NoticeTextBuilder builder = new(_reachableChats, _inbox);
        return builder.BuildText(task);
    }

    private GroupMessage AddTask(MessageAddressee addressee, int chatCount)
    {
        _reachableChats.CountChats(FakeGroup.GroupId).Returns(chatCount);
        FakeGroup group = new(TimeProvider.System);
        return group.AddMessage(FakeGroup.OwnerId, "#task") with { Addressee = addressee };
    }

    private void SetUnread(GroupMessage task, string? recipientId)
    {
        InboxMessage content = new() { Kind = InboxMessageKind.Task, Message = task, IsFromOwner = true };
        Letter letter = new() { GroupId = task.GroupId, SessionId = recipientId, Content = content };
        _inbox.FindUnreadTask(task.GroupId, task.Id).Returns(letter);
    }
}
