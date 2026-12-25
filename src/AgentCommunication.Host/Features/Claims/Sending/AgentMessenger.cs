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

    public ValueTask<GroupMessage> SendAsync(AgentPost post, CancellationToken cancellationToken)
    {
        return _queue.RunAsync(post.Chat.GroupId, () => SendCoreAsync(post, cancellationToken), cancellationToken);
    }

    public ValueTask<GroupMessage> SendReplyAsync(AgentPost post, CancellationToken cancellationToken)
    {
        return _queue.RunAsync(post.Chat.GroupId, () => SendReplyCoreAsync(post, cancellationToken), cancellationToken);
    }

    public ValueTask WaitForSendingAsync(long groupId, CancellationToken cancellationToken)
    {
        return _queue.RunAsync(groupId, () => ValueTask.CompletedTask, cancellationToken);
    }

    // Перевірка всередині черги: інакше дві одночасні відповіді разом обійшли б межу.
    private async ValueTask<GroupMessage> SendReplyCoreAsync(AgentPost post, CancellationToken cancellationToken)
    {
        await _limiter.CheckLimitAsync(post, cancellationToken);
        return await SendCoreAsync(post, cancellationToken);
    }

    private async ValueTask<GroupMessage> SendCoreAsync(AgentPost post, CancellationToken cancellationToken)
    {
        OutgoingMessage outgoing = new()
        {
            GroupId = post.Chat.GroupId,
            Text = post.Text.Text,
            Spans = post.Text.Spans,
            ReplyToId = post.ReplyToId,
        };
        _sentMessages.CheckState();
        GroupMessage sent = await _messenger.SendAsync(outgoing, cancellationToken);

        SentMessage record = new()
        {
            Chat = post.Chat,
            MessageId = sent.Id,
            Kind = post.Kind,
            SentAt = sent.SentAt,
        };
        // Повідомлення вже в групі: скасований запит не має лишити його без автора.
        await TryRememberAsync(record, CancellationToken.None);
        await _history.AddAsync(sent, CancellationToken.None);
        return sent;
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
