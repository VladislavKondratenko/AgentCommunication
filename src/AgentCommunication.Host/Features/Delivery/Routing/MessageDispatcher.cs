using AgentCommunication.Domain.Connection;
using AgentCommunication.Domain.Messages;
using AgentCommunication.Host.Features.Claims;
using AgentCommunication.Host.Features.Claims.History;
using AgentCommunication.Host.Features.Claims.Sending;
using AgentCommunication.Host.Features.Delivery.Inbox;
using AgentCommunication.Telegram;

namespace AgentCommunication.Host.Features.Delivery.Routing;

internal sealed class MessageDispatcher : IMessageDispatcher
{
    private readonly ITelegramConnection _connection;
    private readonly IAgentMessenger _messenger;
    private readonly IClaimCatalog _catalog;
    private readonly IGroupHistory _history;
    private readonly ILetterBuilder _letterBuilder;
    private readonly IVoiceTranscriber _transcriber;
    private readonly IChatInbox _inbox;

    public MessageDispatcher(
        ITelegramConnection connection,
        IAgentMessenger messenger,
        IClaimCatalog catalog,
        IGroupHistory history,
        ILetterBuilder letterBuilder,
        IVoiceTranscriber transcriber,
        IChatInbox inbox)
    {
        _connection = connection;
        _messenger = messenger;
        _catalog = catalog;
        _history = history;
        _letterBuilder = letterBuilder;
        _transcriber = transcriber;
        _inbox = inbox;
    }

    public async ValueTask DispatchAsync(MessageBatch batch, CancellationToken cancellationToken)
    {
        ConnectionStatus status = _connection.Status;
        long ownerId = status.UserId ?? throw NotConnectedErrors.BuildException(status.State);
        if (batch.Messages.Any(x => x.AuthorId == ownerId))
        {
            // Власне повідомлення могло прийти раніше, ніж надсилання записало, який чат його автор.
            await _messenger.WaitForSendingAsync(batch.GroupId, cancellationToken);
        }

        LetterBatch letterBatch = await BuildLettersAsync(batch, ownerId, cancellationToken);
        IReadOnlyList<GroupMessage> voices = _transcriber.FindVoices(letterBatch);
        if (voices.Count > 0)
        {
            await AddReadyLettersAsync(letterBatch, voices[0].Id, cancellationToken);
            letterBatch = await _transcriber.FillTranscriptsAsync(letterBatch, voices, cancellationToken);
        }

        await _inbox.AddBatchAsync(letterBatch, cancellationToken);
    }

    private async ValueTask<LetterBatch> BuildLettersAsync(
        MessageBatch batch, long ownerId, CancellationToken cancellationToken)
    {
        IReadOnlyList<GroupMessage> history = await _history.GetMessagesAsync(batch.GroupId, cancellationToken);
        RoutingContext context = new()
        {
            OwnerId = ownerId,
            ActiveClaims = await _catalog.GetActiveClaimsAsync(batch.GroupId, cancellationToken),
            History = history,
        };
        return new()
        {
            Source = batch,
            Letters = [.. batch.Messages.SelectMany(x => _letterBuilder.BuildLetters(x, context))],
        };
    }

    // Лише те, що написано до першого голосового: решта, прийшовши раніше за нього, порушила б порядок розмови.
    private async ValueTask AddReadyLettersAsync(
        LetterBatch batch, long firstVoiceId, CancellationToken cancellationToken)
    {
        LetterBatch ready = batch.SelectBefore(firstVoiceId);
        if (ready.Letters.Count > 0)
        {
            await _inbox.AddBatchAsync(ready, cancellationToken);
        }
    }
}
