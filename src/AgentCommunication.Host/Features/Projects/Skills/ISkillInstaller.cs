namespace AgentCommunication.Host.Features.Projects.Skills;

/// <summary>
/// Скіл із правилами спілкування в репозиторії (X32). Спершу знаходиться зміна — усі відмови тут, файли ще не чіпано, —
/// потім вона виконується.
/// </summary>
internal interface ISkillInstaller
{
    /// <summary>Null — робити нічого: скіл уже поточний або його правила людина. Чужий скіл — DomainException.</summary>
    public ValueTask<SkillChange?> FindInstallChangeAsync(string root, CancellationToken cancellationToken);

    /// <summary>Null — прибирати нічого: файлу немає, він чужий або його правила людина.</summary>
    public ValueTask<SkillChange?> FindRemovalChangeAsync(string root, CancellationToken cancellationToken);

    /// <summary>Виконує зміну скіла, потім continueAsync; збій continueAsync повертає скіл назад.</summary>
    public ValueTask ApplyAsync(
        SkillChange? change, Func<CancellationToken, ValueTask> continueAsync, CancellationToken cancellationToken);
}
