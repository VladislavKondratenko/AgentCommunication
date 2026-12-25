namespace AgentCommunication.Host.Features.Projects.Repositories;

/// <summary>Утиліта змінює лише особисті файли людини: зміна файлу, який відстежує git, потрапила б до колег.</summary>
internal interface IUntrackedFileGuard
{
    /// <summary>Файл відстежується або репозиторію немає — DomainException.</summary>
    public ValueTask<GitFolders> GetFoldersAsync(string root, string relativePath, CancellationToken cancellationToken);
}
