using AgentCommunication.Domain.Errors;
using AgentCommunication.Host.Resources;

namespace AgentCommunication.Host.Features.Projects.Repositories;

internal sealed class UntrackedFileGuard : IUntrackedFileGuard
{
    private readonly IGitFolderLocator _gitFolderLocator;
    private readonly IGitIndexReader _indexReader;

    public UntrackedFileGuard(IGitFolderLocator gitFolderLocator, IGitIndexReader indexReader)
    {
        _gitFolderLocator = gitFolderLocator;
        _indexReader = indexReader;
    }

    public async ValueTask<GitFolders> GetFoldersAsync(
        string root, string relativePath, CancellationToken cancellationToken)
    {
        GitFolders? folders = await _gitFolderLocator.FindGitFoldersAsync(root, cancellationToken);
        if (folders is null)
        {
            string missingMessage = Texts.Format(Texts.RepositoryNotFound, root);
            throw new DomainException(ErrorCode.InvalidInput, missingMessage);
        }

        bool isTracked = await _indexReader.IsTrackedAsync(folders, relativePath, cancellationToken);
        string trackedMessage = Texts.Format(Texts.FileTracked, relativePath);
        return isTracked ? throw new DomainException(ErrorCode.InvalidInput, trackedMessage) : folders;
    }
}
