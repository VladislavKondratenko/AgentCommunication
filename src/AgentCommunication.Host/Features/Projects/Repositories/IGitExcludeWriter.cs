namespace AgentCommunication.Host.Features.Projects.Repositories;

/// <summary>Особистий список ігнорування клону (.git/info/exclude): у коміт він не потрапляє. Чужа тека чи
/// посилання — DomainException.</summary>
internal interface IGitExcludeWriter
{
    public ValueTask EnsureExcludedAsync(GitFolders folders, string relativePath, CancellationToken cancellationToken);
}
