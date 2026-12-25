using AgentCommunication.Domain.Errors;
using AgentCommunication.Domain.Messages;
using AgentCommunication.Telegram.Connection;
using AgentCommunication.Telegram.Gateway;
using AgentCommunication.Telegram.Resources;

namespace AgentCommunication.Telegram.Messaging;

internal sealed class MessageSender : IMessageSender
{
    private const int LastMessageOnly = 1;

    private readonly IGatewayHolder _holder;
    private readonly IGroupWhitelist _whitelist;
    private readonly ISendQuota _quota;
    private readonly IDeliveryChecker _deliveryChecker;
    private readonly SemaphoreSlim _sendOrder = new(1);

    public MessageSender(
        IGatewayHolder holder, IGroupWhitelist whitelist, ISendQuota quota, IDeliveryChecker deliveryChecker)
    {
        _holder = holder;
        _whitelist = whitelist;
        _quota = quota;
        _deliveryChecker = deliveryChecker;
    }

    public async ValueTask<GroupMessage> SendAsync(OutgoingMessage message, CancellationToken cancellationToken)
    {
        OutgoingMessage prepared = PrepareMessage(message);
        await _sendOrder.WaitAsync(cancellationToken);
        try
        {
            return await SendCoreAsync(prepared, cancellationToken);
        }
        catch (GatewayException exception)
        {
            throw GatewayErrors.ConvertToDomain(exception);
        }
        finally
        {
            _sendOrder.Release();
        }
    }

    private static OutgoingMessage PrepareMessage(OutgoingMessage message)
    {
        if (string.IsNullOrWhiteSpace(message.Text))
        {
            throw new DomainException(ErrorCode.InvalidInput, Texts.MessageEmpty);
        }

        if (message.ReplyToId is <= 0 or > int.MaxValue)
        {
            throw new DomainException(ErrorCode.InvalidInput, Texts.ReplyTargetInvalid);
        }

        return message with { Text = MarkedTextBuilder.BuildText(message.Text) };
    }

    private async ValueTask<GroupMessage> SendCoreAsync(OutgoingMessage message, CancellationToken cancellationToken)
    {
        GroupAccess.RequireAllowed(_whitelist, message.GroupId);
        ITelegramGateway gateway = _holder.Current ?? throw GatewayErrors.BuildNotConnected();
        HistoryPageQuery lastQuery = new() { GroupId = message.GroupId, BeforeId = 0, Limit = LastMessageOnly };
        HistoryPage last = await gateway.ReadHistoryPageAsync(lastQuery, cancellationToken);
        await _quota.CheckAndAddAsync(message.GroupId, cancellationToken);

        SentMessageTrace trace = new()
        {
            Message = message,
            PreviousId = last.NewestId ?? 0,
            AuthorId = gateway.AccountId,
        };
        return await SendOnceAsync(gateway, trace);
    }

    // Далі скасування не діє: покинуте посередині надсилання лишило б невідомим, чи є повідомлення в групі.
    private async ValueTask<GroupMessage> SendOnceAsync(ITelegramGateway gateway, SentMessageTrace trace)
    {
        try
        {
            return await gateway.SendAsync(trace.Message, CancellationToken.None);
        }
        catch (GatewayException exception) when (exception.Failure == GatewayFailure.Unavailable)
        {
            return await _deliveryChecker.FindSentAsync(trace, CancellationToken.None);
        }
    }
}
