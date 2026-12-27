using System.Collections.Immutable;
using AgentCommunication.Domain.Messages;
using AgentCommunication.Telegram.Connection;
using AgentCommunication.Telegram.Gateway;

namespace AgentCommunication.Telegram.Messaging;

internal sealed class GroupMessenger : IGroupMessenger
{
    private readonly IGatewayHolder _holder;
    private readonly IGroupWhitelist _whitelist;
    private readonly IHistoryReader _historyReader;
    private readonly IMessageSender _sender;

    public GroupMessenger(
        IGatewayHolder holder, IGroupWhitelist whitelist, IHistoryReader historyReader, IMessageSender sender)
    {
        _holder = holder;
        _whitelist = whitelist;
        _historyReader = historyReader;
        _sender = sender;
    }

    public async ValueTask<IReadOnlyList<GroupMessage>> ReadHistoryAsync(
        HistoryQuery query, CancellationToken cancellationToken)
    {
        ITelegramGateway gateway = RequireGateway(query.GroupId);
        HistoryRange range = new() { GroupId = query.GroupId, Since = query.Since, AfterId = 0 };
        try
        {
            HistorySlice history = await _historyReader.ReadAsync(gateway, range, cancellationToken);
            return history.Messages;
        }
        catch (GatewayException exception)
        {
            throw GatewayErrors.ConvertToDomain(exception);
        }
    }

    public ValueTask<IUploadedImage> UploadImageAsync(
        OutgoingMessage message, OutgoingImage image, CancellationToken cancellationToken) =>
        _sender.UploadImageAsync(message, image, cancellationToken);
    public ValueTask<GroupMessage> SendAsync(OutgoingMessage message, CancellationToken cancellationToken) =>
        _sender.SendAsync(message, cancellationToken);

    public async ValueTask<AttachmentContent> DownloadAttachmentAsync(
        AttachmentQuery query, CancellationToken cancellationToken)
    {
        ITelegramGateway gateway = RequireGateway(query.GroupId);
        try
        {
            return IsMessageId(query.MessageId)
                ? await gateway.DownloadAttachmentAsync(query, cancellationToken)
                : throw AttachmentErrors.BuildMissing(query.Kind);
        }
        catch (GatewayException exception)
        {
            throw GatewayErrors.ConvertToDomain(exception);
        }
    }

    public async ValueTask<string?> FindTranscriptAsync(VoiceQuery query, CancellationToken cancellationToken)
    {
        ITelegramGateway gateway = RequireGateway(query.GroupId);
        try
        {
            return IsMessageId(query.MessageId) ? await gateway.FindTranscriptAsync(query, cancellationToken) : null;
        }
        catch (GatewayException exception)
        {
            throw GatewayErrors.ConvertToDomain(exception);
        }
    }

    public async ValueTask<IReadOnlyDictionary<long, OwnerReaction>> ReadOwnerReactionsAsync(
        ReactionQuery query, CancellationToken cancellationToken)
    {
        ITelegramGateway gateway = RequireGateway(query.GroupId);
        ReactionQuery possible = query with { MessageIds = [.. query.MessageIds.Where(IsMessageId)] };
        try
        {
            return possible.MessageIds.Count > 0
                ? await gateway.ReadOwnerReactionsAsync(possible, cancellationToken)
                : ImmutableDictionary<long, OwnerReaction>.Empty;
        }
        catch (GatewayException exception)
        {
            throw GatewayErrors.ConvertToDomain(exception);
        }
    }

    // Telegram має 32-бітні id: більше число мовчки перетворилося б на id іншого повідомлення.
    private static bool IsMessageId(long messageId) => messageId is > 0 and <= int.MaxValue;

    private ITelegramGateway RequireGateway(long groupId)
    {
        GroupAccess.RequireAllowed(_whitelist, groupId);
        return _holder.Current ?? throw GatewayErrors.BuildNotConnected();
    }
}
