namespace AgentCommunication.Host.Features.Projects.Repositories;

/// <summary>Службові теки git для кореня клону чи worktree; null — .git немає або він пошкоджений.</summary>
internal interface IGitFolderLocator
{
    public ValueTask<GitFolders?> FindGitFoldersAsync(string root, CancellationToken cancellationToken);
}
