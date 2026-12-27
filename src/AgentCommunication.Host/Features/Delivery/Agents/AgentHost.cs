using AgentCommunication.Domain.Claims;
using AgentCommunication.Domain.Messages;
using AgentCommunication.Host.Features.Claims;
using AgentCommunication.Host.Features.Claims.Close;
using AgentCommunication.Host.Features.Claims.History;
using AgentCommunication.Host.Features.Claims.Reply;
using AgentCommunication.Host.Features.Claims.Submit;
using AgentCommunication.Host.Features.Delivery.Inbox;
using AgentCommunication.Host.Features.Images.Download;
using AgentCommunication.Host.Features.Images.Send;
using AgentCommunication.Protocol.Agents;
using AgentCommunication.Telegram;

namespace AgentCommunication.Host.Features.Delivery.Agents;

internal sealed class AgentHost : IAgentHost
{
    private readonly IChatPreparer _chatPreparer;
    private readonly IClaimSubmitter _submitter;
    private readonly IClaimCloser _closer;
    private readonly IReplySender _replySender;
    private readonly IAttachmentDownloader _downloader;
    private readonly IImageSender _imageSender;
    private readonly IClaimCatalog _catalog;
    private readonly IChatInbox _inbox;

    public AgentHost(
        IChatPreparer chatPreparer,
        IClaimSubmitter submitter,
        IClaimCloser closer,
        IReplySender replySender,
        IAttachmentDownloader downloader,
        IImageSender imageSender,
        IClaimCatalog catalog,
        IChatInbox inbox)
    {
        _chatPreparer = chatPreparer;
        _submitter = submitter;
        _closer = closer;
        _replySender = replySender;
        _downloader = downloader;
        _imageSender = imageSender;
        _catalog = catalog;
        _inbox = inbox;
    }

    public async ValueTask<SubmitClaimResult> SubmitClaimAsync(
        SubmitClaimRequest request, CancellationToken cancellationToken)
    {
        AgentChat chat = await _chatPreparer.PrepareChatAsync(request.Session, cancellationToken);
        return await _submitter.SubmitAsync(chat, request.Details, cancellationToken);
    }

    public async ValueTask CloseClaimAsync(CloseClaimRequest request, CancellationToken cancellationToken)
    {
        ClaimClosing closing = new()
        {
            Chat = await _chatPreparer.PrepareChatAsync(request.Session, cancellationToken),
            ClaimId = request.ClaimId,
            Kind = request.Kind,
        };
        await _closer.CloseAsync(closing, cancellationToken);
    }

    public async ValueTask SendReplyAsync(ReplyRequest request, CancellationToken cancellationToken)
    {
        AgentChat chat = await _chatPreparer.PrepareChatAsync(request.Session, cancellationToken);
        await _replySender.SendAsync(chat, request, cancellationToken);
    }

    public async ValueTask<string> DownloadImageAsync(AttachmentRequest request, CancellationToken cancellationToken)
    {
        DownloadedFile image = await DownloadAsync(request, AttachmentKind.Image, cancellationToken);
        return image.Path;
    }

    public ValueTask<DownloadedFile> DownloadFileAsync(AttachmentRequest request, CancellationToken cancellationToken)
    {
        return DownloadAsync(request, AttachmentKind.File, cancellationToken);
    }

    public async ValueTask SendImageAsync(SendImageRequest request, CancellationToken cancellationToken)
    {
        AgentChat chat = await _chatPreparer.PrepareChatAsync(request.Session, cancellationToken);
        await _imageSender.SendAsync(chat, request, cancellationToken);
    }

    // Роль зберігається локально, тож з'єднання з Telegram не потрібне.
    public async ValueTask SetOrchestratorAsync(OrchestratorRequest request, CancellationToken cancellationToken)
    {
        OrchestratorAppointment appointment = new()
        {
            Chat = await _chatPreparer.GetChatAsync(request.Session, cancellationToken),
            IsReplacing = request.IsReplacing,
        };
        await _inbox.SetOrchestratorAsync(appointment, cancellationToken);
    }

    public async ValueTask<IReadOnlyList<Claim>> GetActiveClaimsAsync(
        AgentSession session, CancellationToken cancellationToken)
    {
        AgentChat chat = await _chatPreparer.PrepareChatAsync(session, cancellationToken);
        return await _catalog.GetActiveClaimsAsync(chat.GroupId, cancellationToken);
    }

    // З'єднання тут не чекаємо: метод викликає хук на кожен запит людини.
    public async ValueTask<IReadOnlyList<Claim>> GetOwnClaimsAsync(
        AgentSession session, CancellationToken cancellationToken)
    {
        AgentChat chat = await _chatPreparer.GetChatAsync(session, cancellationToken);
        return _catalog.GetOwnClaims(chat);
    }

    public async ValueTask<IReadOnlyList<InboxMessage>> ReadNewMessagesAsync(
        AgentSession session, CancellationToken cancellationToken)
    {
        AgentChat chat = await _chatPreparer.GetChatAsync(session, cancellationToken);
        return await _inbox.ReadAsync(chat, cancellationToken);
    }

    private async ValueTask<DownloadedFile> DownloadAsync(
        AttachmentRequest request, AttachmentKind kind, CancellationToken cancellationToken)
    {
        AgentChat chat = await _chatPreparer.PrepareChatAsync(request.Session, cancellationToken);
        AttachmentQuery attachment = new() { GroupId = chat.GroupId, MessageId = request.MessageId, Kind = kind };
        return await _downloader.FetchAsync(attachment, cancellationToken);
    }
}
