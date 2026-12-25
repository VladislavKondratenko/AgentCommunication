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
        GroupAccess.RequireAllowed(_whitelist, query.GroupId);
        ITelegramGateway gateway = _holder.Current ?? throw GatewayErrors.BuildNotConnected();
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

    public ValueTask<GroupMessage> SendAsync(OutgoingMessage message, CancellationToken cancellationToken) =>
        _sender.SendAsync(message, cancellationToken);
}
