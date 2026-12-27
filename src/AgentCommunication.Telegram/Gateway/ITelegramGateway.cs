using AgentCommunication.Domain.Connection;
using AgentCommunication.Domain.Messages;

namespace AgentCommunication.Telegram.Gateway;

/// <summary>Тонка обгортка над одним з'єднанням бібліотеки; усі помилки — <see cref="GatewayException"/>.</summary>
internal interface ITelegramGateway : IAsyncDisposable
{
    public long AccountId { get; }
    public ValueTask<TelegramAccount> RequestQrLoginAsync(Action<string> publishUrl, CancellationToken cancellationToken);
    public ValueTask<TelegramAccount> RequestPhoneLoginAsync(string phone, CancellationToken cancellationToken);
    public ValueTask<TelegramAccount> ResumeLoginAsync(CancellationToken cancellationToken);
    public ValueTask CloseSessionAsync(CancellationToken cancellationToken);
    public ValueTask<IReadOnlyList<GroupSummary>> GetGroupsAsync(CancellationToken cancellationToken);
    public ValueTask<GroupSummary> ConvertGroupAsync(long groupId, CancellationToken cancellationToken);
    /// <summary>Супергрупа, на яку вже перетворено звичайну групу; null — перетворення не видно.</summary>
    public ValueTask<GroupSummary?> FindConvertedGroupAsync(long groupId, CancellationToken cancellationToken);
    public ValueTask<IReadOnlyList<long>> GetSupergroupIdsAsync(CancellationToken cancellationToken);
    public ValueTask<HistoryPage> ReadHistoryPageAsync(HistoryPageQuery query, CancellationToken cancellationToken);
    public ValueTask<GroupMessage> SendAsync(OutgoingMessage message, CancellationToken cancellationToken);
    /// <summary>Лише передає байти в Telegram; у групі зображення з'являється після <see cref="SendImageAsync"/>.</summary>
    public ValueTask<UploadedImage> UploadImageAsync(OutgoingImage image, CancellationToken cancellationToken);
    public ValueTask<GroupMessage> SendImageAsync(
        OutgoingMessage message, UploadedImage image, CancellationToken cancellationToken);
    public ValueTask<AttachmentContent> DownloadAttachmentAsync(AttachmentQuery query, CancellationToken cancellationToken);
    /// <summary>Null — Telegram не розшифрував або не встиг.</summary>
    public ValueTask<string?> FindTranscriptAsync(VoiceQuery query, CancellationToken cancellationToken);
    /// <summary>Лише реакції самого власника акаунта; повідомлень без зрозумілої відповіді у словнику немає.</summary>
    public ValueTask<IReadOnlyDictionary<long, OwnerReaction>> ReadOwnerReactionsAsync(
        ReactionQuery query, CancellationToken cancellationToken);
    public ValueTask<GroupPosition> ReadPositionAsync(long groupId, CancellationToken cancellationToken);
    public ValueTask<GroupChanges> ReadChangesAsync(GroupPosition position, CancellationToken cancellationToken);
    /// <summary>Закінчується лише винятком: з'єднання втрачено або читання скасовано.</summary>
    public IAsyncEnumerable<GatewaySignal> ReadSignalsAsync(CancellationToken cancellationToken);
}
