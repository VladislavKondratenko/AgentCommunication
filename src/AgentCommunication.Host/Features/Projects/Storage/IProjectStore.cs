namespace AgentCommunication.Host.Features.Projects.Storage;

/// <summary>
/// Сховище проєктів. Зміни виконуються по черзі, кожна бачить результат попередньої; виняток у зміні лишає все як було.
/// </summary>
internal interface IProjectStore
{
    public IReadOnlyList<ProjectSettings> GetProjects();
    public ValueTask UpdateAsync(
        Func<IReadOnlyList<ProjectSettings>, IReadOnlyList<ProjectSettings>> change, CancellationToken cancellationToken);
}
