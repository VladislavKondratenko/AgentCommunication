using AgentCommunication.Domain.Errors;
using AgentCommunication.Domain.Projects;
using AgentCommunication.Host.Resources;

namespace AgentCommunication.Host.Features.Projects.Repositories;

internal sealed class RepositoryReader : IRepositoryReader
{
    private const string GitEntry = ".git";
    private const string ConfigFile = "config";

    private readonly IOriginParser _originParser;
    private readonly IGitFolderLocator _gitFolderLocator;

    public RepositoryReader(IOriginParser originParser, IGitFolderLocator gitFolderLocator)
    {
        _originParser = originParser;
        _gitFolderLocator = gitFolderLocator;
    }

    public async ValueTask<RepositoryInfo> GetRepositoryAsync(string folder, CancellationToken cancellationToken)
    {
        RepositoryInfo? repository = await FindRepositoryAsync(folder, cancellationToken);
        string message = Texts.Format(Texts.RepositoryNotFound, folder);
        return repository ?? throw new DomainException(ErrorCode.InvalidInput, message);
    }

    public async ValueTask<RepositoryInfo?> FindRepositoryAsync(string folder, CancellationToken cancellationToken)
    {
        string? root = FindRoot(folder);
        if (root is null)
        {
            return null;
        }

        GitFolders? folders = await _gitFolderLocator.FindGitFoldersAsync(root, cancellationToken);
        string? configPath = folders is null ? null : Path.Combine(folders.Common, ConfigFile);
        if (File.Exists(configPath) is false)
        {
            return null;
        }

        string config = await File.ReadAllTextAsync(configPath, cancellationToken);
        string? name = _originParser.FindRepositoryName(config);
        return name is null ? null : new RepositoryInfo { Name = name, Folder = root };
    }

    private static string? FindRoot(string folder)
    {
        // Відносний шлях означав би теку фонового процесу, а не того, хто питає.
        string? current = Path.IsPathFullyQualified(folder) ? Path.GetFullPath(folder) : null;
        while (current is not null && Path.Exists(Path.Combine(current, GitEntry)) is false)
        {
            current = Path.GetDirectoryName(current);
        }

        return current is null ? null : Path.TrimEndingDirectorySeparator(current);
    }
}
