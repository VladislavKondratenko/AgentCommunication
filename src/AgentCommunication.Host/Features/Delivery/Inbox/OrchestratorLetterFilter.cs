using AgentCommunication.Domain.Claims;
using AgentCommunication.Host.Features.Claims;
using AgentCommunication.Protocol.Agents;

namespace AgentCommunication.Host.Features.Delivery.Inbox;

internal sealed class OrchestratorLetterFilter : IOrchestratorLetterFilter
{
    // Новини чекають наступного ходу: довгий перелік лише забрав би в чату контекст.
    private const int MaximumNewsCount = 20;

    private readonly IClaimMessageParser _parser;

    public OrchestratorLetterFilter(IClaimMessageParser parser)
    {
        _parser = parser;
    }

    public DeliveryState RemoveUnneeded(DeliveryState state, long groupId)
    {
        AgentChat? orchestrator = state.FindOrchestrator(groupId);
        IReadOnlyList<Letter> letters = [.. state.Letters.Where(x => x.GroupId == groupId)];
        IReadOnlyList<Letter> undeliverable = [.. letters.Where(x => IsUndeliverable(x, orchestrator))];

        IReadOnlyList<Letter> news =
        [
            .. letters.Except(undeliverable).Where(x => x.Content.Kind is InboxMessageKind.ClaimNews),
        ];
        IReadOnlyList<Letter> finished = FindFinished(news);
        IEnumerable<Letter> excess = news
            .Except(finished)
            .OrderByDescending(x => x.Content.Message.Id)
            .Skip(MaximumNewsCount);

        HashSet<Letter> unneeded = [.. undeliverable, .. finished, .. excess];
        return unneeded.Count == 0
            ? state
            : state with { Letters = [.. state.Letters.Where(x => unneeded.Contains(x) is false)] };
    }

    private static bool IsUndeliverable(Letter letter, AgentChat? orchestrator)
    {
        return letter.IsForOrchestrator() && (orchestrator is null || orchestrator.SessionId == letter.SenderId);
    }

    private IReadOnlyList<Letter> FindFinished(IReadOnlyList<Letter> news)
    {
        HashSet<long> unreadIds = [.. news.Select(x => x.Content.Message.Id)];
        IReadOnlyList<Letter> closings =
        [
            .. news.Where(x => IsClosing(x) && unreadIds.Contains(x.Content.Message.ReplyToId.GetValueOrDefault())),
        ];
        HashSet<long?> closedIds = [.. closings.Select(x => x.Content.Message.ReplyToId)];

        return [.. closings, .. news.Where(x => closedIds.Contains(x.Content.Message.Id))];
    }

    private bool IsClosing(Letter letter)
    {
        return _parser.ParseClosing(letter.Content.Message.Text) is not ClaimClosingKind.None;
    }
}
