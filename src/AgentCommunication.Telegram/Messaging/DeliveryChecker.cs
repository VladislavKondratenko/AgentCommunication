using AgentCommunication.Domain.Errors;
using AgentCommunication.Domain.Messages;
using AgentCommunication.Telegram.Connection;
using AgentCommunication.Telegram.Gateway;
using AgentCommunication.Telegram.Resources;

namespace AgentCommunication.Telegram.Messaging;

internal sealed class DeliveryChecker : IDeliveryChecker
{
    private const int Attempts = 3;

    // За цей час з'єднання зазвичай устигає відновитися.
    private static readonly TimeSpan Pause = TimeSpan.FromSeconds(5);

    private readonly IGatewayHolder _holder;
    private readonly IHistoryReader _historyReader;
    private readonly TimeProvider _timeProvider;

    public DeliveryChecker(IGatewayHolder holder, IHistoryReader historyReader, TimeProvider timeProvider)
    {
        _holder = holder;
        _historyReader = historyReader;
        _timeProvider = timeProvider;
    }

    public async ValueTask<GroupMessage> FindSentAsync(SentMessageTrace trace, CancellationToken cancellationToken)
    {
        for (int attempt = 0; attempt < Attempts; attempt++)
        {
            await Task.Delay(Pause, _timeProvider, cancellationToken);
            GroupMessage? sent = await TryFindAsync(trace, cancellationToken);
            if (sent is not null)
            {
                return sent;
            }
        }

        throw new DomainException(ErrorCode.DeliveryUnknown, Texts.DeliveryUnknown);
    }

    private async ValueTask<GroupMessage?> TryFindAsync(SentMessageTrace trace, CancellationToken cancellationToken)
    {
        ITelegramGateway? gateway = _holder.Current;
        if (gateway is null)
        {
            return null;
        }

        HistoryRange range = new()
        {
            GroupId = trace.Message.GroupId,
            Since = DateTimeOffset.MinValue,
            AfterId = trace.PreviousId,
        };
        try
        {
            HistorySlice history = await _historyReader.ReadAsync(gateway, range, cancellationToken);
            return history.Messages.FirstOrDefault(
                message => IsSameContent(message, trace) && IsOwn(message, history, trace.AuthorId));
        }
        catch (GatewayException)
        {
            // Відповіді й досі немає: наступна спроба або чесне «невідомо».
            return null;
        }
    }

    // Той самий текст без зображення — інше повідомлення, і навпаки.
    private static bool IsSameContent(GroupMessage message, SentMessageTrace trace)
    {
        bool hasImage = message.Attachment is { Kind: AttachmentKind.Image };
        bool isImageExpected = trace.Image is not null;
        return message.Text == trace.Message.Text && hasImage == isImageExpected;
    }

    // В анонімного адміністратора автор — сама група, тож його повідомлення видно лише за ознакою вихідного.
    private static bool IsOwn(GroupMessage message, HistorySlice history, long accountId) =>
        message.AuthorId == accountId || history.OutgoingIds.Contains(message.Id);
}
