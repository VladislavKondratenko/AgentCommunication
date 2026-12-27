using AgentCommunication.Protocol.Agents;

namespace AgentCommunication.Host.Features.Delivery.Inbox;

/// <summary>Замінює непрочитані листи, чиї повідомлення відтоді змінили чи видалили.</summary>
internal static class LetterRenewal
{
    public static DeliveryState ReplaceLetters(DeliveryState state, LetterBatch batch, DateTimeOffset now)
    {
        IReadOnlyList<Letter> obsolete = [.. state.Letters.Where(x => LetterFreshness.IsObsolete(x, batch.Source))];
        if (obsolete.Count == 0)
        {
            return state;
        }

        IEnumerable<Letter> renewed = batch.Letters
            .Where(x => LetterFreshness.IsRenewal(x, obsolete))
            .Select(x => LetterTranscript.RestoreText(x, obsolete))
            .Select(x => SetRecipient(x, obsolete).MarkAssigned(now));
        // Якщо відповідь власника лишилася, об'єднання листів знову прибере повернену задачу.
        IEnumerable<Letter> answers = obsolete
            .Where(x => AnsweredTaskRule.IsTaskDeleted(x, batch.Source) is false)
            .Select(x => AnsweredTaskRule.ReplaceTask(x, batch.Source));
        IReadOnlyList<Letter> returned = AnsweredTaskRule.BuildReturnedTasks(answers);
        return state with { Letters = [.. state.Letters.Except(obsolete), .. renewed, .. returned] };
    }

    // Чат уже міг отримати сигнал про задачу: після редагування вона лишається в нього, а не будить іншого.
    private static Letter SetRecipient(Letter letter, IReadOnlyList<Letter> obsolete)
    {
        if (letter.Content.Kind is not InboxMessageKind.Task)
        {
            return letter;
        }

        Letter? previous = obsolete.FirstOrDefault(
            x => x.Content.Kind is InboxMessageKind.Task && x.Content.Message.Id == letter.Content.Message.Id);
        return previous?.SessionId is string sessionId
            ? letter with { SessionId = sessionId, IsFromQueue = previous.IsFromQueue, AssignedAt = previous.AssignedAt }
            : letter;
    }
}
