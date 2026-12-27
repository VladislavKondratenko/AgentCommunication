using AgentCommunication.Domain.Messages;
using AgentCommunication.Host.Features.Claims.History;
using AgentCommunication.Protocol.Agents;

namespace AgentCommunication.Host.Features.Delivery.Inbox;

/// <summary>Чи відповідає непрочитаний лист тому, що зараз у групі.</summary>
internal static class LetterFreshness
{
    public static bool IsObsolete(Letter letter, MessageBatch batch)
    {
        if (letter.GroupId != batch.GroupId)
        {
            return false;
        }

        if (AnsweredTaskRule.IsTaskDeleted(letter, batch))
        {
            return true;
        }

        GroupMessage known = LetterTranscript.ReplaceText(letter.Content.Message, transcript: null);
        GroupMessage? current = batch.Messages.FirstOrDefault(x => x.Id == known.Id);
        if (current is null)
        {
            // Новіше за прочитану історію — не видалене: сервер міг віддати її трохи застарілою, і задача загубилася б.
            return batch.Kind is MessageBatchKind.History && batch.Messages.Any(x => x.Id > known.Id);
        }

        // Власник відповів на те запитання, яке бачив: чинна редакція в групі відповіді не скасовує (X63).
        if (letter.Content.Kind is InboxMessageKind.OwnerReaction)
        {
            return false;
        }

        return current != known && MessageVersion.IsOutdated(current, known) is false;
    }

    /// <summary>
    /// Про перетин кожен чат має власний лист: хто свій уже прочитав, вдруге його не отримує. Якщо ж досі це була новина для
    /// оркестратора, перетин з'явився щойно, і його листів ще ніхто не читав.
    /// </summary>
    public static bool IsRenewal(Letter letter, IReadOnlyList<Letter> obsolete)
    {
        bool isPersonal = letter.Content.Kind is InboxMessageKind.OverlappingClaim;
        return obsolete
            .Where(x => x.Content.Message.Id == letter.Content.Message.Id)
            .Any(previous => isPersonal is false
                || previous.SessionId == letter.SessionId
                || previous.Content.Kind is InboxMessageKind.ClaimNews);
    }
}
