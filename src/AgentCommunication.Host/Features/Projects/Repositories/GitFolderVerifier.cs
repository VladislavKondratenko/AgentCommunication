using System.Text.RegularExpressions;

namespace AgentCommunication.Host.Features.Projects.Repositories;

// partial вимагає генератор регулярних виразів (S1).
internal sealed partial class GitFolderVerifier : IGitFolderVerifier
{
    private const string GitEntry = ".git";
    private const string BackReferenceFile = "gitdir";
    private const string ConfigFile = "config";
    private const string PathGroup = "path";
    private const string CommonFromWorktree = "../..";

    public async ValueTask<bool> IsOwnAsync(GitFolders folders, CancellationToken cancellationToken)
    {
        string entry = Path.Combine(folders.Root, GitEntry);
        DirectoryInfo folder = new(entry);
        if (folder.Exists)
        {
            return folder.LinkTarget is null && IsSamePath(folders.Common, entry);
        }

        return IsSamePath(folders.Worktree, folders.Common)
            ? await IsOwnSubmoduleAsync(folders, cancellationToken)
            : await IsOwnWorktreeAsync(folders, cancellationToken);
    }

    // Git сам записує в службову теку worktree зворотний шлях до його файлу .git.
    private static async ValueTask<bool> IsOwnWorktreeAsync(GitFolders folders, CancellationToken cancellationToken)
    {
        string path = Path.Combine(folders.Worktree, BackReferenceFile);
        string expectedCommon = Path.GetFullPath(CommonFromWorktree, folders.Worktree);
        if (File.Exists(path) is false || IsSamePath(folders.Common, expectedCommon) is false)
        {
            return false;
        }

        string content = await File.ReadAllTextAsync(path, cancellationToken);
        string referenced = Path.GetFullPath(content.Trim(), folders.Worktree);
        return IsSamePath(referenced, Path.Combine(folders.Root, GitEntry));
    }

    // У підмодуля зворотний шлях — core.worktree у його конфігурації.
    private static async ValueTask<bool> IsOwnSubmoduleAsync(GitFolders folders, CancellationToken cancellationToken)
    {
        string path = Path.Combine(folders.Common, ConfigFile);
        string config = File.Exists(path) ? await File.ReadAllTextAsync(path, cancellationToken) : string.Empty;
        Match worktree = MatchWorktree().Match(config);
        if (worktree.Success is false)
        {
            return false;
        }

        string referenced = Path.GetFullPath(worktree.Groups[PathGroup].Value, folders.Common);
        return IsSamePath(referenced, folders.Root);
    }

    // Диски Windows і macOS типово не розрізняють регістру.
    private static bool IsSamePath(string first, string second)
    {
        string firstTarget = ResolveLinks(first);
        string secondTarget = ResolveLinks(second);
        return firstTarget.Equals(secondTarget, StringComparison.OrdinalIgnoreCase);
    }

    // Git записує шлях без посилань, а людина могла обрати теку через посилання: на macOS /tmp веде в /private/tmp.
    private static string ResolveLinks(string path)
    {
        string absolutePath = Path.GetFullPath(path);
        string fullPath = Path.TrimEndingDirectorySeparator(absolutePath);
        string? parent = Path.GetDirectoryName(fullPath);
        if (parent is null)
        {
            return fullPath;
        }

        string resolvedParent = ResolveLinks(parent);
        string fileName = Path.GetFileName(fullPath);
        string resolved = Path.Combine(resolvedParent, fileName);
        DirectoryInfo folder = new(resolved);
        FileSystemInfo? target = folder.LinkTarget is null ? null : folder.ResolveLinkTarget(returnFinalTarget: true);
        return target?.FullName ?? resolved;
    }

    [GeneratedRegex(
        """^\s*worktree\s*=\s*"?(?<path>[^"\r\n]+?)"?\s*$""",
        RegexOptions.IgnoreCase | RegexOptions.Multiline | RegexOptions.CultureInvariant)]
    private static partial Regex MatchWorktree();
}
