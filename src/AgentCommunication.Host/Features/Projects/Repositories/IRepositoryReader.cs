using AgentCommunication.Domain.Projects;

namespace AgentCommunication.Host.Features.Projects.Repositories;

/// <summary>Репозиторій, якому належить тека: клон, worktree або будь-яка підтека. Git не запускається.</summary>
internal interface IRepositoryReader
{
    /// <summary>Null — тека не в репозиторії або origin не має виду owner/repo.</summary>
    public ValueTask<RepositoryInfo?> FindRepositoryAsync(string folder, CancellationToken cancellationToken);

    /// <summary>Те саме, але відсутній репозиторій — помилка з поясненням для людини.</summary>
    public ValueTask<RepositoryInfo> GetRepositoryAsync(string folder, CancellationToken cancellationToken);
}
