using AgentCommunication.Domain.Projects;

namespace AgentCommunication.Host.Features.Projects.Services;

/// <summary>Налаштовані пари «репозиторій — група». Worktree і клон в іншій теці належать тому самому проєкту.</summary>
internal interface IProjectRegistry
{
    /// <summary>Проєкт теки або null; AreHooksInstalled тут не заповнено.</summary>
    public ValueTask<ProjectSummary?> FindByFolderAsync(string folder, CancellationToken cancellationToken);

    /// <summary>Поточні пари: зміна видна одразу після збереження. AreHooksInstalled тут не заповнено.</summary>
    public ValueTask<IReadOnlyList<ProjectSummary>> GetAllAsync(CancellationToken cancellationToken);

    /// <summary>Те саме зі станом хуків: читає файл кожного репозиторію, тож лише для вікна.</summary>
    public ValueTask<IReadOnlyList<ProjectSummary>> GetAllWithHooksAsync(CancellationToken cancellationToken);
}
