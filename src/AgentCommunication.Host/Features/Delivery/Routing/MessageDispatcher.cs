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
    private readonly IChatInbox _inbox;

    public MessageDispatcher(
        ITelegramConnection connection,
        IAgentMessenger messenger,
        IClaimCatalog catalog,
        IGroupHistory history,
        ILetterBuilder letterBuilder,
        IChatInbox inbox)
    {
        _connection = connection;
        _messenger = messenger;
        _catalog = catalog;
        _history = history;
        _letterBuilder = letterBuilder;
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

        IReadOnlyList<GroupMessage> history = await _history.GetMessagesAsync(batch.GroupId, cancellationToken);
        RoutingContext context = new()
        {
            OwnerId = ownerId,
            ActiveClaims = await _catalog.GetActiveClaimsAsync(batch.GroupId, cancellationToken),
            History = history,
        };
        LetterBatch letterBatch = new()
        {
            Source = batch,
            Letters = [.. batch.Messages.SelectMany(x => _letterBuilder.BuildLetters(x, context))],
        };
        await _inbox.AddBatchAsync(letterBatch, cancellationToken);
    }
}
