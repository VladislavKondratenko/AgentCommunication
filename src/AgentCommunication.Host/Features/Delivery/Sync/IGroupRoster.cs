namespace AgentCommunication.Host.Features.Delivery.Sync;

/// <summary>Групи проєктів: чиї дані ще потрібні й кому бракує пропущеного.</summary>
internal interface IGroupRoster
{
    /// <summary>
    /// Прибирає все про групи, яких уже немає серед проєктів. Пошкоджений стан — помилка тут, до звернень у мережу.
    /// </summary>
    public ValueTask UpdateAsync(CancellationToken cancellationToken);

    /// <summary>Групи, які час дочитати: після входу, розриву, збою чи додавання проєкту.</summary>
    public ValueTask<IReadOnlyList<long>> FindBehindGroupsAsync(CancellationToken cancellationToken);
}
