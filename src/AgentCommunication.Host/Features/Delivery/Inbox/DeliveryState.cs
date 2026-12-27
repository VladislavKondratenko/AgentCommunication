using System.Text.Json.Serialization;
using AgentCommunication.Host.Features.Claims;
using AgentCommunication.Host.Features.Claims.Storage;
using AgentCommunication.Protocol.Agents;

namespace AgentCommunication.Host.Features.Delivery.Inbox;

/// <summary>
/// Стан доставки. Позиції груп і листи лежать в одному файлі навмисно: один запис не дає ні загубити, ні подвоїти лист.
/// </summary>
internal sealed record class DeliveryState : IStoredState
{
    public static string FileName => "delivery.json";

    public IReadOnlyList<HandledPosition> Positions { get; init; } = [];
    public IReadOnlyList<ChatPresence> Chats { get; init; } = [];
    /// <summary>Оркестратори груп, щонайбільше один на групу (X44).</summary>
    public IReadOnlyList<AgentChat> Orchestrators { get; init; } = [];
    /// <summary>Хто прочитав відповіді власника на чужі задачі, щонайбільше один чат на задачу (X58).</summary>
    public IReadOnlyList<TaskHolder> TaskHolders { get; init; } = [];
    [JsonIgnore]
    public IReadOnlyList<Letter> Letters { get; init; } = [];

    // Бета 6 вважає файл пошкодженим через невідомий вид листа, а невідоме поле пропускає: нові види лежать окремо.
    [JsonInclude]
    [JsonPropertyName(nameof(Letters))]
    private IReadOnlyList<Letter> FamiliarLetters
    {
        get => [.. Letters.Where(x => IsNewKind(x) is false)];
        init => Letters = [.. Letters, .. value];
    }

    [JsonInclude]
    private IReadOnlyList<Letter> OrchestratorLetters
    {
        get => [.. Letters.Where(IsNewKind)];
        init => Letters = [.. Letters, .. value];
    }

    public AgentChat? FindOrchestrator(long groupId)
    {
        return Orchestrators.FirstOrDefault(x => x.GroupId == groupId);
    }

    /// <summary>Чи звертався чат так недавно, що його ще не можна вважати закритим, навіть без каналу (X44).</summary>
    public bool IsSeenRecently(AgentChat chat, DateTimeOffset now)
    {
        return Chats.Any(x => x.Chat == chat && x.IsRecent(now));
    }

    private static bool IsNewKind(Letter letter)
    {
        return letter.Content.Kind is InboxMessageKind.PersonMessage or InboxMessageKind.ClaimNews;
    }
}
