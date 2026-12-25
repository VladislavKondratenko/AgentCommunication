namespace AgentCommunication.Host.Features.Projects.Skills;

/// <summary>Файл скіла в репозиторії; за посиланнями не ходить.</summary>
internal interface ISkillFile
{
    public bool IsLinked(string root);

    /// <summary>Null — файлу немає; посилання на шляху — DomainException.</summary>
    public ValueTask<string?> FindTextAsync(string root, CancellationToken cancellationToken);

    /// <summary>Замінює або прибирає файл цілком. Вміст уже не той, що в PreviousText, — DomainException без змін.</summary>
    public ValueTask ReplaceAsync(SkillChange change, CancellationToken cancellationToken);
}
