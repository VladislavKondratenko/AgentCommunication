using AgentCommunication.Domain.Connection;
using AgentCommunication.Domain.Messages;
using AgentCommunication.Telegram.Notices;
using TL;
using WTelegram;

namespace AgentCommunication.Telegram.Gateway;

/// <summary>З'єднання через WTelegramClient.</summary>
internal sealed class WTelegramGateway : ITelegramGateway
{
    // Telegram радить звичайним акаунтам просити 10–100 подій за раз.
    private const int ChangesLimit = 100;

    private readonly Client _client;
    private readonly ClientSettings _settings;
    private readonly LibraryCallRunner _calls;
    private readonly SupergroupFinder _groups;
    private readonly BasicGroupConversion _conversion;
    private readonly AttachmentTransfer _attachments;
    private readonly OwnerReactionReader _reactions;
    private readonly VoiceTranscriber _voices;
    private readonly SignalQueue _signals;

    public WTelegramGateway(
        Client client,
        ClientSettings settings,
        LibraryCallRunner calls,
        SupergroupFinder groups,
        VoiceTranscriber voices,
        SignalQueue signals)
    {
        _client = client;
        _settings = settings;
        _calls = calls;
        _groups = groups;
        _conversion = new(client, calls);
        _attachments = new(client, calls, groups);
        _reactions = new(client, calls, groups);
        _voices = voices;
        _signals = signals;
    }

    public long AccountId => _client.UserId;

    public async ValueTask<TelegramAccount> RequestQrLoginAsync(
        Action<string> publishUrl, CancellationToken cancellationToken)
    {
        User user = await _calls.RunLoginAsync(
            () => _client.LoginWithQRCode(PublishQrCode, ct: cancellationToken), cancellationToken);
        return await CompleteLoginAsync(user, cancellationToken);

        void PublishQrCode(string url, DateTime expiresAt)
        {
            _calls.AcceptQuestion();
            publishUrl(url);
            _calls.WaitWhenExpired(expiresAt, cancellationToken);
        }
    }

    public async ValueTask<TelegramAccount> RequestPhoneLoginAsync(string phone, CancellationToken cancellationToken)
    {
        _settings.SetPhone(phone);
        User user = await _calls.RunLoginAsync(() => _client.LoginUserIfNeeded(), cancellationToken);
        return await CompleteLoginAsync(user, cancellationToken);
    }

    public async ValueTask<TelegramAccount> ResumeLoginAsync(CancellationToken cancellationToken)
    {
        if (_client.UserId == 0)
        {
            throw new GatewayException(GatewayFailure.Revoked, NoticeCode.LoginRevoked);
        }

        User user = await _calls.RunAsync(
            () => _client.LoginUserIfNeeded(reloginOnFailedResume: false), cancellationToken);
        return await CompleteLoginAsync(user, cancellationToken);
    }

    public async ValueTask CloseSessionAsync(CancellationToken cancellationToken)
    {
        await _calls.RunAsync(() => _client.Auth_LogOut(), cancellationToken);
    }

    public ValueTask<IReadOnlyList<GroupSummary>> GetGroupsAsync(CancellationToken cancellationToken) =>
        _groups.LoadGroupsAsync(cancellationToken);
    public ValueTask<GroupSummary> ConvertGroupAsync(long groupId, CancellationToken cancellationToken) =>
        _conversion.ConvertAsync(groupId, cancellationToken);
    public ValueTask<GroupSummary?> FindConvertedGroupAsync(long groupId, CancellationToken cancellationToken) =>
        _conversion.FindConvertedAsync(groupId, cancellationToken);
    public ValueTask<IReadOnlyList<long>> GetSupergroupIdsAsync(CancellationToken cancellationToken) =>
        _groups.GetIdsAsync(cancellationToken);
    public IAsyncEnumerable<GatewaySignal> ReadSignalsAsync(CancellationToken cancellationToken) =>
        _signals.ReadAllAsync(cancellationToken);

    public async ValueTask<HistoryPage> ReadHistoryPageAsync(HistoryPageQuery query, CancellationToken cancellationToken)
    {
        Channel group = await _groups.FindAsync(query.GroupId, cancellationToken);
        InputPeer peer = group.ToInputPeer();
        int beforeId = (int)query.BeforeId;

        Messages_MessagesBase history = await _calls.RunAsync(
            () => _client.Messages_GetHistory(peer, offset_id: beforeId, limit: query.Limit), cancellationToken);
        return HistoryPageBuilder.BuildPage(history, LoadOwner(history));
    }

    public ValueTask<GroupMessage> SendAsync(OutgoingMessage message, CancellationToken cancellationToken) =>
        SendCoreAsync(message, media: null, cancellationToken);
    public ValueTask<UploadedImage> UploadImageAsync(OutgoingImage image, CancellationToken cancellationToken) =>
        _attachments.UploadAsync(image, cancellationToken);
    public ValueTask<GroupMessage> SendImageAsync(
        OutgoingMessage message, UploadedImage image, CancellationToken cancellationToken) =>
        SendCoreAsync(message, image.Media, cancellationToken);
    public ValueTask<AttachmentContent> DownloadAttachmentAsync(AttachmentQuery query, CancellationToken cancellationToken) =>
        _attachments.DownloadAsync(query, cancellationToken);
    public ValueTask<IReadOnlyDictionary<long, OwnerReaction>> ReadOwnerReactionsAsync(
        ReactionQuery query, CancellationToken cancellationToken) =>
        _reactions.ReadAsync(query, cancellationToken);

    public ValueTask<string?> FindTranscriptAsync(VoiceQuery query, CancellationToken cancellationToken)
    {
        return _voices.FindTranscriptAsync(query, RequestTranscriptAsync, cancellationToken);

        async Task<Messages_TranscribedAudio> RequestTranscriptAsync(CancellationToken limitedToken)
        {
            Channel group = await _groups.FindAsync(query.GroupId, limitedToken);
            return await _client.Messages_TranscribeAudio(group, (int)query.MessageId);
        }
    }

    public async ValueTask<GroupPosition> ReadPositionAsync(long groupId, CancellationToken cancellationToken)
    {
        Channel group = await _groups.FindAsync(groupId, cancellationToken);
        Messages_ChatFull details = await _calls.RunAsync(() => _client.Channels_GetFullChannel(group), cancellationToken);
        return details.full_chat is ChannelFull full
            ? new() { GroupId = groupId, Value = full.pts }
            : throw new GatewayException(GatewayFailure.Rejected, NoticeCode.GroupUnavailable);
    }

    public async ValueTask<GroupChanges> ReadChangesAsync(GroupPosition position, CancellationToken cancellationToken)
    {
        Channel group = await _groups.FindAsync(position.GroupId, cancellationToken);
        Updates_ChannelDifferenceBase difference = await _calls.RunAsync(
            () => _client.Updates_GetChannelDifference(group, null, position.Value, ChangesLimit), cancellationToken);
        return GroupChangesBuilder.BuildChanges(difference, LoadOwner(difference));
    }

    public async ValueTask DisposeAsync()
    {
        _calls.Dispose();
        try
        {
            await _client.DisposeAsync();
        }
        catch (Exception)
        {
            // Зі з'єднанням уже покінчено; збій бібліотеки на закритті нічого не змінює й за межу не виходить (A3).
        }
    }

    private async ValueTask<TelegramAccount> CompleteLoginAsync(User user, CancellationToken cancellationToken)
    {
        // Після цього запиту Telegram починає надсилати оновлення новому з'єднанню.
        await _calls.RunAsync(() => _client.Updates_GetState(), cancellationToken);
        string name = GroupMessageBuilder.BuildName(user) ?? GroupMessageBuilder.BuildUnknownName(user.id);
        return new() { UserId = user.id, Name = name };
    }

    private User GetOwner() =>
        _client.User ?? throw new GatewayException(GatewayFailure.Unavailable, NoticeCode.NoConnection);

    // Якщо власник писав у групу, відповідь несе його чинні імена: окремий запит не потрібен.
    private User LoadOwner(IPeerResolver answer)
    {
        User owner = GetOwner();
        OwnerUsernames.AcceptPeers(owner, answer);
        return owner;
    }

    private GroupMessage BuildSent(Message sent)
    {
        User owner = GetOwner();
        return GroupMessageBuilder.BuildMessage(sent, owner, owner);
    }

    private async ValueTask<GroupMessage> SendCoreAsync(
        OutgoingMessage message, InputMedia? media, CancellationToken cancellationToken)
    {
        Channel group = await _groups.FindAsync(message.GroupId, cancellationToken);
        InputPeer peer = group.ToInputPeer();
        int replyToId = (int)(message.ReplyToId ?? 0);
        MessageEntity[]? entities = MessageEntityBuilder.BuildEntities(message.Spans);

        Message? sent = await _calls.RunAsync(
            () => _client.SendMessageAsync(
                peer,
                message.Text,
                media,
                reply_to_msg_id: replyToId,
                entities: entities,
                preview: Client.LinkPreview.Disabled),
            cancellationToken);

        // Бібліотека повертає null, коли не впізнала повідомлення у відповіді: чи воно в групі, невідомо.
        return sent is null
            ? throw new GatewayException(GatewayFailure.Unavailable, NoticeCode.NoConnection)
            : BuildSent(sent);
    }
}
