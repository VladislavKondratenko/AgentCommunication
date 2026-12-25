namespace AgentCommunication.Host.Features.Projects.Repositories;

/// <summary>Чи відстежує git файл: читається .git/index, git не запускається.</summary>
internal interface IGitIndexReader
{
    /// <summary>Формат, з якого цього не дізнатися напевно, — DomainException, а не «ні».</summary>
    public ValueTask<bool> IsTrackedAsync(GitFolders folders, string relativePath, CancellationToken cancellationToken);
}
