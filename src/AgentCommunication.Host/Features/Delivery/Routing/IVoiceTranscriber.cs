using AgentCommunication.Domain.Messages;
using AgentCommunication.Host.Features.Delivery.Inbox;

namespace AgentCommunication.Host.Features.Delivery.Routing;

/// <summary>
/// Додає до нових листів текст голосових (X54): лише від власника та у відповідь чатам власника, бо спроб Telegram дає
/// обмаль.
/// </summary>
internal interface IVoiceTranscriber
{
    /// <summary>Голосові, які варто розшифрувати, за зростанням id; нічого не запитує.</summary>
    public IReadOnlyList<GroupMessage> FindVoices(LetterBatch batch);

    /// <summary>Межа часу одна на всі голосові. Лист, голосове якого не розшифровано, лишається без тексту.</summary>
    public ValueTask<LetterBatch> FillTranscriptsAsync(
        LetterBatch batch, IReadOnlyList<GroupMessage> voices, CancellationToken cancellationToken);
}
