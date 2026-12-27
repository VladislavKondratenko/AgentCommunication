namespace AgentCommunication.Domain.Claims;

/// <summary>Що з історії групи враховує лік відповідей одного чату (X45): самої історії для цього замало.</summary>
public sealed record class OwnReplies
{
    /// <summary>Повідомлення чату, на які діє межа.</summary>
    public required IReadOnlySet<long> ReplyIds { get; init; }
    /// <summary>
    /// Запитання, на які власник відповів реакцією (X63): його слово без окремого повідомлення, тож стоїть на місці запитання.
    /// </summary>
    public required IReadOnlySet<long> AnsweredQuestionIds { get; init; }
}
