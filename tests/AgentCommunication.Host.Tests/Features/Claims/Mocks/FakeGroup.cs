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
    private readonly List<OutgoingMessage> _outgoing = [];
    private readonly List<OutgoingImage> _uploadedImages = [];
    private readonly List<long> _transcribedIds = [];
    private readonly List<ReactionQuery> _reactionQueries = [];

    private long _lastId;

    public FakeGroup(TimeProvider timeProvider)
    {
        _timeProvider = timeProvider;
    }

    public int ReadCount { get; private set; }
    public int SendAttemptCount { get; private set; }
    public int SentCount { get; private set; }
    public long LastSentId { get; private set; }
    public int DownloadCount { get; private set; }
    public AttachmentKind LastDownloadKind { get; private set; }
    public IReadOnlyList<OutgoingMessage> Outgoing => _outgoing;

    /// <summary>Зображення, чиї байти почали передаватися, хоч би чим це скінчилося.</summary>
    public IReadOnlyList<OutgoingImage> UploadedImages => _uploadedImages;

    /// <summary>Доки не завершено, передача зображення триває.</summary>
    public Task UploadGate { get; set; } = Task.CompletedTask;
    public bool IsReadFailing { get; set; }
    public long? FailingGroupId { get; set; }
    public long? HangingGroupId { get; set; }
    public bool IsReadLagging { get; set; }
    public Exception? SendFailure { get; set; }
    public byte[] AttachmentContent { get; set; } = [];
    public DateTimeOffset? AttachmentEditedAt { get; set; }

    /// <summary>Доки не завершено, завантаження триває.</summary>
    public Task DownloadGate { get; set; } = Task.CompletedTask;
    public string? Transcript { get; set; }
    public Exception? TranscriptFailure { get; set; }

    /// <summary>Доки не завершено, розшифрування триває.</summary>
    public Task TranscriptGate { get; set; } = Task.CompletedTask;

    /// <summary>Голосові, на які витрачено спробу розшифрування.</summary>
    public IReadOnlyList<long> TranscribedIds => _transcribedIds;

    /// <summary>Реакції самого власника за id повідомлення.</summary>
    public Dictionary<long, OwnerReaction> OwnerReactions { get; } = [];

    public Exception? ReactionFailure { get; set; }

    /// <summary>Виконується, коли запит реакцій уже в дорозі, а відповіді ще немає.</summary>
    public Func<ValueTask> DuringReactionRead { get; set; } = () => ValueTask.CompletedTask;

    /// <summary>Кожне звернення по реакції, зокрема й невдале.</summary>
    public IReadOnlyList<ReactionQuery> ReactionQueries => _reactionQueries;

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

    public GroupMessage AddAttachment(GroupMessage draft, AttachmentKind kind)
    {
        MessageAttachment attachment = new() { Kind = kind };
        GroupMessage message = draft with { Attachment = attachment };
        ReplaceMessage(message);
        return message;
    }

    public GroupMessage AddAlbumImage(long authorId, string text, long albumId)
    {
        GroupMessage draft = AddMessage(authorId, text);
        return AddToAlbum(draft, AttachmentKind.Image, albumId);
    }

    public GroupMessage AddAlbumFile(long authorId, string text, long albumId)
    {
        GroupMessage draft = AddMessage(authorId, text);
        return AddToAlbum(draft, AttachmentKind.File, albumId);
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

    public async ValueTask<IUploadedImage> UploadImageAsync(
        OutgoingMessage message, OutgoingImage image, CancellationToken cancellationToken)
    {
        _uploadedImages.Add(image);
        await UploadGate.WaitAsync(cancellationToken);
        return new FakeUploadedImage();
    }

    public ValueTask<GroupMessage> SendAsync(OutgoingMessage message, CancellationToken cancellationToken)
    {
        SendAttemptCount++;
        if (SendFailure is not null)
        {
            throw SendFailure;
        }

        GroupMessage sent = AddReply(OwnerId, $"{AgentMark.Value} {message.Text}", message.ReplyToId);
        SentCount++;
        LastSentId = sent.Id;
        _outgoing.Add(message);
        AfterPublished(sent);
        return ValueTask.FromResult(sent);
    }

    public async ValueTask<AttachmentContent> DownloadAttachmentAsync(
        AttachmentQuery query, CancellationToken cancellationToken)
    {
        DownloadCount++;
        LastDownloadKind = query.Kind;
        await DownloadGate.WaitAsync(cancellationToken);
        return new() { Content = AttachmentContent, EditedAt = AttachmentEditedAt };
    }

    public async ValueTask<string?> FindTranscriptAsync(VoiceQuery query, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _transcribedIds.Add(query.MessageId);
        await TranscriptGate.WaitAsync(cancellationToken);
        return TranscriptFailure is null ? Transcript : throw TranscriptFailure;
    }

    public async ValueTask<IReadOnlyDictionary<long, OwnerReaction>> ReadOwnerReactionsAsync(
        ReactionQuery query, CancellationToken cancellationToken)
    {
        _reactionQueries.Add(query);
        if (query.GroupId == FailingGroupId)
        {
            throw new DomainException(ErrorCode.TelegramFailed, "no network");
        }

        if (ReactionFailure is not null)
        {
            throw ReactionFailure;
        }

        await DuringReactionRead();
        return OwnerReactions.Where(x => query.MessageIds.Contains(x.Key)).ToDictionary();
    }

    private GroupMessage AddToAlbum(GroupMessage draft, AttachmentKind kind, long albumId)
    {
        MessageAttachment attachment = new() { Kind = kind, AlbumId = albumId };
        GroupMessage message = draft with { Attachment = attachment };
        ReplaceMessage(message);
        return message;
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
