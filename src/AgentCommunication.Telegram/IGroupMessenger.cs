using AgentCommunication.Domain.Messages;

namespace AgentCommunication.Telegram;

/// <summary>Читання й надсилання в межах білого списку й ліміту (A13).</summary>
public interface IGroupMessenger
{
    public ValueTask<IReadOnlyList<GroupMessage>> ReadHistoryAsync(HistoryQuery query, CancellationToken cancellationToken);
    /// <summary>
    /// Передає байти, поки в групі ще нічого немає; результат прикладають до того самого повідомлення й надсилають.
    /// Усе, через що надсилання відмовило б, перевіряється тут до мережі, але ліміт не списується.
    /// </summary>
    public ValueTask<IUploadedImage> UploadImageAsync(
        OutgoingMessage message, OutgoingImage image, CancellationToken cancellationToken);
    public ValueTask<GroupMessage> SendAsync(OutgoingMessage message, CancellationToken cancellationToken);
    /// <summary>Немає повідомлення чи вкладення саме такого виду або воно завелике — DomainException з InvalidInput.</summary>
    public ValueTask<AttachmentContent> DownloadAttachmentAsync(
        AttachmentQuery query, CancellationToken cancellationToken);
    /// <summary>Null — Telegram не розшифрував: вичерпано безплатні спроби, запис задовгий або минув час очікування.</summary>
    public ValueTask<string?> FindTranscriptAsync(VoiceQuery query, CancellationToken cancellationToken);
    /// <summary>
    /// Відповіді власника реакцією (X63) за id повідомлення. Реакції інших людей не враховуються ніколи; повідомлень без
    /// зрозумілої відповіді у словнику немає.
    /// </summary>
    public ValueTask<IReadOnlyDictionary<long, OwnerReaction>> ReadOwnerReactionsAsync(
        ReactionQuery query, CancellationToken cancellationToken);
}
