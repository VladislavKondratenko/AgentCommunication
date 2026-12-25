namespace AgentCommunication.Host.Features.Projects.Repositories;

/// <summary>
/// Чи справді службова тека належить цій робочій копії: файл .git може вказувати куди завгодно, а писати дозволено лише у
/// свій репозиторій.
/// </summary>
internal interface IGitFolderVerifier
{
    public ValueTask<bool> IsOwnAsync(GitFolders folders, CancellationToken cancellationToken);
}
