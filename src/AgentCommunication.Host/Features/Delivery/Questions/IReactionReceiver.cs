namespace AgentCommunication.Host.Features.Delivery.Questions;

/// <summary>Забирає реакції власника й кладе їх у скриньки чатів, що питали (X63).</summary>
internal interface IReactionReceiver
{
    /// <summary>
    /// Один запит до Telegram на всі запитання групи. Перша побачена реакція остаточна: далі це запитання закрите. Без
    /// реакції закривається лише запитання, чий строк минув.
    /// </summary>
    public ValueTask LoadReactionsAsync(
        long groupId, IReadOnlyList<OpenQuestion> questions, CancellationToken cancellationToken);
}
