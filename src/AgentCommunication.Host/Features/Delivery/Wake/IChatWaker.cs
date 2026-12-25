namespace AgentCommunication.Host.Features.Delivery.Wake;

/// <summary>Повідомляє чатам, що для них є непрочитане (X43).</summary>
internal interface IChatWaker
{
    /// <summary>
    /// Призначає задачі й подає кожному чатові щонайбільше один сигнал. Невдалий сигнал повторює наступний прохід; чат, що
    /// не відповів двічі поспіль, втрачає канал, і його задачу отримає інший. Одночасні проходи не підтримуються.
    /// </summary>
    public ValueTask SendSignalsAsync(CancellationToken cancellationToken);

    /// <summary>Перевіряє канали; закритим вважає чат, що не відповів двічі поспіль.</summary>
    public ValueTask RemoveClosedChatsAsync(CancellationToken cancellationToken);
}
