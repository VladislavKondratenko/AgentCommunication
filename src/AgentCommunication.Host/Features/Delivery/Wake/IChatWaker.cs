namespace AgentCommunication.Host.Features.Delivery.Wake;

/// <summary>Повідомляє чатам, що для них є непрочитане (X43).</summary>
internal interface IChatWaker
{
    /// <summary>
    /// Призначає задачі й подає кожному чатові щонайбільше один сигнал. Недосяжний чат втрачає канал, і це сповіщає про
    /// зміну: наступний прохід віддасть його задачу іншому. Одночасні проходи не підтримуються.
    /// </summary>
    public ValueTask SendSignalsAsync(CancellationToken cancellationToken);

    /// <summary>Прибирає канали закритих чатів.</summary>
    public ValueTask RemoveClosedChatsAsync(CancellationToken cancellationToken);
}
