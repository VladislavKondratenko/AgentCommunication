using AgentCommunication.Domain.Messages;
using TL;

namespace AgentCommunication.Telegram.Gateway;

/// <summary>
/// Відповіді власника з реакцій на щойно перечитаних повідомленнях. Рахується лише реакція поточного акаунта: чужа не
/// може погодити нічого за власника (A5, X63).
/// </summary>
internal static class OwnerReactionBuilder
{
    private const string YesEmoji = "👍";
    private const string NoEmoji = "👎";
    // Символ вигляду після емодзі: деякі програми додають його, і без нього рядки не збіглися б.
    private const char VariationSelector = '\uFE0F';

    /// <summary>Повідомлень без зрозумілої відповіді у словнику немає.</summary>
    public static IReadOnlyDictionary<long, OwnerReaction> BuildReactions(
        Messages_MessagesBase answer, ReactionQuery query)
    {
        return answer.Messages
            .OfType<Message>()
            .Where(x => IsRequested(x, query))
            .DistinctBy(x => x.id)
            .Select(x => (Id: (long)x.id, Reaction: FindReaction(x.reactions)))
            .Where(x => x.Reaction is not OwnerReaction.None)
            .ToDictionary(x => x.Id, x => x.Reaction);
    }

    private static bool IsRequested(Message message, ReactionQuery query) =>
        query.MessageIds.Contains(message.id) && GroupMessageBuilder.ComputePeerId(message.peer_id) == query.GroupId;

    private static OwnerReaction FindReaction(MessageReactions? reactions)
    {
        // У скороченому вигляді Telegram не каже, котрі реакції власні: відповідь покаже наступне читання.
        if (reactions is null || reactions.flags.HasFlag(MessageReactions.Flags.min))
        {
            return OwnerReaction.None;
        }

        HashSet<string> chosen =
        [
            .. reactions.results
                .Where(x => x.flags.HasFlag(ReactionCount.Flags.has_chosen_order))
                .Select(x => x.reaction)
                .OfType<ReactionEmoji>()
                .Select(x => x.emoticon.TrimEnd(VariationSelector)),
        ];
        return (chosen.Contains(YesEmoji), chosen.Contains(NoEmoji)) switch
        {
            (true, false) => OwnerReaction.Yes,
            (false, true) => OwnerReaction.No,
            _ => OwnerReaction.None,
        };
    }
}
