namespace AgentCommunication.Host.Features.Projects.Repositories;

internal sealed class GitFolderLocator : IGitFolderLocator
{
    private const string GitEntry = ".git";
    private const string GitFolderPrefix = "gitdir:";
    private const string CommonFolderFile = "commondir";

    public async ValueTask<GitFolders?> FindGitFoldersAsync(string root, CancellationToken cancellationToken)
    {
        string entry = Path.Combine(root, GitEntry);
        string? worktreeFolder = Directory.Exists(entry) ? entry : await FindReferencedFolderAsync(root, cancellationToken);
        if (worktreeFolder is null)
        {
            return null;
        }

        string commonFolder = await FindCommonFolderAsync(worktreeFolder, cancellationToken);
        return new() { Root = root, Worktree = worktreeFolder, Common = commonFolder };
    }

    // У worktree й підмодуля .git — файл із шляхом до справжньої теки.
    private static async ValueTask<string?> FindReferencedFolderAsync(string root, CancellationToken cancellationToken)
    {
        string entry = Path.Combine(root, GitEntry);
        string content = File.Exists(entry) ? await File.ReadAllTextAsync(entry, cancellationToken) : string.Empty;
        if (content.StartsWith(GitFolderPrefix, StringComparison.Ordinal) is false)
        {
            return null;
        }

        string path = content[GitFolderPrefix.Length..].Trim();
        return Path.GetFullPath(path, root);
    }

    private static async ValueTask<string> FindCommonFolderAsync(string gitFolder, CancellationToken cancellationToken)
    {
        string path = Path.Combine(gitFolder, CommonFolderFile);
        if (File.Exists(path) is false)
        {
            return gitFolder;
        }

        string content = await File.ReadAllTextAsync(path, cancellationToken);
        return Path.GetFullPath(content.Trim(), gitFolder);
    }
}
