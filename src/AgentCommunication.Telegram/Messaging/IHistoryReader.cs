using AgentCommunication.Telegram.Gateway;

namespace AgentCommunication.Telegram.Messaging;

/// <summary>Читає історію сторінками від найновішого; результат — за зростанням id (A7).</summary>
internal interface IHistoryReader
{
    public ValueTask<HistorySlice> ReadAsync(
        ITelegramGateway gateway, HistoryRange range, CancellationToken cancellationToken);
}
