using AgentCommunication.Domain.Errors;
using AgentCommunication.Domain.Messages;
using AgentCommunication.Telegram;

namespace AgentCommunication.Host.Tests.Features.Claims.Mocks;

/// <summary>Групи Telegram у пам'яті: нумерують повідомлення, додають позначку агента й пам'ятають історію.</summary>
internal sealed class FakeGroup : IGroupMessenger
{
    public const long GroupId = -100;
    public const long OtherGroupId = -200;
    public const long OwnerId = 1;
    public const long ColleagueId = 2;

    private readonly TimeProvider _timeProvider;
    private readonly List<GroupMessage> _messages = [];

    private long _lastId;

    public FakeGroup(TimeProvider timeProvider)
    {
        _timeProvider = timeProvider;
    }

    public int ReadCount { get; private set; }
    public int SentCount { get; private set; }
    public bool IsReadFailing { get; set; }
    public long? FailingGroupId { get; set; }
    public long? HangingGroupId { get; set; }
    public bool IsReadLagging { get; set; }

    /// <summary>Виконується, коли повідомлення вже в групі, а відправник ще не отримав відповіді.</summary>
    public Action<GroupMessage> AfterPublished { get; set; } = _ => { };

    public GroupMessage AddMessage(long authorId, string text)
    {
        return AddReply(authorId, text, null);
    }

    public GroupMessage AddReply(long authorId, string text, long? replyToId)
    {
        GroupMessage message = BuildMessage(authorId, text) with { ReplyToId = replyToId };
        _messages.Add(message);
        return message;
    }

    public GroupMessage AddToOtherGroup(long authorId, string text)
    {
        GroupMessage message = BuildMessage(authorId, text) with { GroupId = OtherGroupId };
        _messages.Add(message);
        return message;
    }

    public void ReplaceMessage(GroupMessage edited)
    {
        int index = _messages.FindIndex(x => x.Id == edited.Id);
        _messages[index] = edited;
    }

    public void Delete(GroupMessage message)
    {
        _messages.RemoveAll(x => x.Id == message.Id);
    }

    public async ValueTask<IReadOnlyList<GroupMessage>> ReadHistoryAsync(
        HistoryQuery query, CancellationToken cancellationToken)
    {
        ReadCount++;
        if (query.GroupId == HangingGroupId)
        {
            await Task.Delay(Timeout.Infinite, cancellationToken);
        }

        if (IsReadFailing || query.GroupId == FailingGroupId)
        {
            throw new DomainException(ErrorCode.TelegramFailed, "no network");
        }

        int hiddenCount = IsReadLagging ? 1 : 0;
        IEnumerable<GroupMessage> visible = _messages.Where(x => x.GroupId == query.GroupId && x.SentAt >= query.Since);
        return [.. visible.SkipLast(hiddenCount)];
    }

    public ValueTask<GroupMessage> SendAsync(OutgoingMessage message, CancellationToken cancellationToken)
    {
        GroupMessage sent = AddReply(OwnerId, $"{AgentMark.Value} {message.Text}", message.ReplyToId);
        SentCount++;
        AfterPublished(sent);
        return ValueTask.FromResult(sent);
    }

    private GroupMessage BuildMessage(long authorId, string text)
    {
        _lastId++;
        return new()
        {
            GroupId = GroupId,
            Id = _lastId,
            AuthorId = authorId,
            AuthorName = $"User{authorId}",
            Text = text,
            SentAt = _timeProvider.GetUtcNow(),
        };
    }
}
