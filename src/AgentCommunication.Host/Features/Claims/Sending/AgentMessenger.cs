using AgentCommunication.Domain.Messages;
using AgentCommunication.Host.Features.Claims.Dialog;
using AgentCommunication.Host.Features.Claims.History;
using AgentCommunication.Telegram;
using Microsoft.Extensions.Logging;

namespace AgentCommunication.Host.Features.Claims.Sending;

internal sealed class AgentMessenger : IAgentMessenger
{
    private readonly IGroupMessenger _messenger;
    private readonly ISentMessageLog _sentMessages;
    private readonly IGroupHistory _history;
    private readonly IDialogLimiter _limiter;
    private readonly ILogger<AgentMessenger> _logger;
    private readonly GroupQueue _queue = new();

    public AgentMessenger(
        IGroupMessenger messenger,
        ISentMessageLog sentMessages,
        IGroupHistory history,
        IDialogLimiter limiter,
        ILogger<AgentMessenger> logger)
    {
        _messenger = messenger;
        _sentMessages = sentMessages;
        _history = history;
        _limiter = limiter;
        _logger = logger;
    }

    public async ValueTask<GroupMessage> SendAsync(AgentPost post, CancellationToken cancellationToken)
    {
        IUploadedImage? image = await UploadImageAsync(post, cancellationToken);
        return await _queue.RunAsync(
            post.Chat.GroupId, () => SendCoreAsync(post, image, cancellationToken), cancellationToken);
    }

    public async ValueTask<GroupMessage> SendReplyAsync(AgentPost post, CancellationToken cancellationToken)
    {
        if (post.Image is not null)
        {
            // Попередня перевірка, щоб не передавати байтів даремно; остаточна — у черзі.
            await _limiter.CheckLimitAsync(post, cancellationToken);
        }

        IUploadedImage? image = await UploadImageAsync(post, cancellationToken);
        return await _queue.RunAsync(
            post.Chat.GroupId, () => SendReplyCoreAsync(post, image, cancellationToken), cancellationToken);
    }

    public ValueTask SendNoticeAsync(OutgoingMessage notice, Func<bool> isNeeded, CancellationToken cancellationToken)
    {
        return _queue.RunAsync(
            notice.GroupId, () => SendNoticeCoreAsync(notice, isNeeded, cancellationToken), cancellationToken);
    }

    public ValueTask WaitForSendingAsync(long groupId, CancellationToken cancellationToken)
    {
        return _queue.RunAsync(groupId, () => ValueTask.CompletedTask, cancellationToken);
    }

    private static OutgoingMessage BuildMessage(AgentPost post)
    {
        return new()
        {
            GroupId = post.Chat.GroupId,
            Text = post.Text.Text,
            Spans = post.Text.Spans,
            ReplyToId = post.ReplyToId,
        };
    }

    // Поза чергою: поки передається велике зображення, решта повідомлень групи не чекає.
    private async ValueTask<IUploadedImage?> UploadImageAsync(AgentPost post, CancellationToken cancellationToken)
    {
        if (post.Image is null)
        {
            return null;
        }

        _sentMessages.CheckState();
        OutgoingMessage message = BuildMessage(post);
        return await _messenger.UploadImageAsync(message, post.Image, cancellationToken);
    }

    // Перевірка всередині черги: інакше дві одночасні відповіді разом обійшли б межу.
    private async ValueTask<GroupMessage> SendReplyCoreAsync(
        AgentPost post, IUploadedImage? image, CancellationToken cancellationToken)
    {
        await _limiter.CheckLimitAsync(post, cancellationToken);
        return await SendCoreAsync(post, image, cancellationToken);
    }

    private async ValueTask<GroupMessage> SendCoreAsync(
        AgentPost post, IUploadedImage? image, CancellationToken cancellationToken)
    {
        OutgoingMessage outgoing = BuildMessage(post) with { Image = image };
        _sentMessages.CheckState();
        GroupMessage sent = await _messenger.SendAsync(outgoing, cancellationToken);

        SentMessage record = new()
        {
            Chat = post.Chat,
            MessageId = sent.Id,
            Kind = post.Kind,
            SentAt = sent.SentAt,
            IsAgreement = post.IsAgreement,
            IsQuestion = post.IsQuestion,
        };
        // Повідомлення вже в групі: скасований запит не має лишити його без автора.
        await TryRememberAsync(record, CancellationToken.None);
        await _history.AddAsync(sent, CancellationToken.None);
        return sent;
    }

    private async ValueTask SendNoticeCoreAsync(
        OutgoingMessage notice, Func<bool> isNeeded, CancellationToken cancellationToken)
    {
        // Після сну чи короткого розриву в пам'яті могло не бути відповіді, яка в групі вже є.
        await _history.FetchMessagesAsync(notice.GroupId, cancellationToken);
        if (isNeeded() is false)
        {
            return;
        }

        GroupMessage sent = await _messenger.SendAsync(notice, cancellationToken);
        await _history.AddAsync(sent, CancellationToken.None);
    }

    private async ValueTask TryRememberAsync(SentMessage record, CancellationToken cancellationToken)
    {
        try
        {
            await _sentMessages.AddAsync(record, cancellationToken);
        }
        catch (Exception exception)
        {
            // Помилка змусила б агента надіслати те саме вдруге, а повідомлення вже в групі.
            _logger.LogError(exception, "Повідомлення {MessageId} надіслано, але не записано на диск", record.MessageId);
        }
    }
}
