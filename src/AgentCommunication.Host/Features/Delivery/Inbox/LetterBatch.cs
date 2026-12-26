namespace AgentCommunication.Host.Features.Delivery.Inbox;

/// <summary>Повідомлення групи й листи, що з них виходять.</summary>
internal sealed record class LetterBatch
{
    public required MessageBatch Source { get; init; }
    public required IReadOnlyList<Letter> Letters { get; init; }

    /// <summary>
    /// Початок порції до вказаного повідомлення. Його можна покласти у скриньки раніше за всю порцію: позиція групи
    /// зсувається лише до нього, тож решта не загубиться, а покладене не подвоїться.
    /// </summary>
    public LetterBatch SelectBefore(long messageId)
    {
        MessageBatch source = Source with { Messages = [.. Source.Messages.Where(x => x.Id < messageId)] };
        return new() { Source = source, Letters = [.. Letters.Where(x => x.Content.Message.Id < messageId)] };
    }
}
