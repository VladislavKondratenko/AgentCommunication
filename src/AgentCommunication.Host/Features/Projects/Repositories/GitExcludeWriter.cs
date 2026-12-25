using AgentCommunication.Domain.Errors;
using AgentCommunication.Host.Resources;

namespace AgentCommunication.Host.Features.Projects.Repositories;

internal sealed class GitExcludeWriter : IGitExcludeWriter
{
    private const string InfoFolder = "info";
    private const string ExcludeFile = "exclude";
    private const char LineEnd = '\n';

    private readonly IGitFolderVerifier _verifier;

    public GitExcludeWriter(IGitFolderVerifier verifier)
    {
        _verifier = verifier;
    }

    // Правила .gitignore не обчислюються: зайвий рядок в особистому файлі нічого не змінює, а помилка в обчисленні
    // пустила б файл у коміт.
    public async ValueTask EnsureExcludedAsync(GitFolders folders, string relativePath, CancellationToken cancellationToken)
    {
        string infoFolder = Path.Combine(folders.Common, InfoFolder);
        string path = Path.Combine(infoFolder, ExcludeFile);
        await EnsureOwnAsync(folders, path, cancellationToken);
        string content = File.Exists(path) ? await File.ReadAllTextAsync(path, cancellationToken) : string.Empty;

        string pattern = $"/{relativePath}";
        if (content.Split(LineEnd).Select(x => x.Trim()).Contains(pattern))
        {
            return;
        }

        bool needsLineEnd = content.Length > 0 && content.EndsWith(LineEnd) is false;
        string addition = needsLineEnd ? $"{LineEnd}{pattern}{LineEnd}" : $"{pattern}{LineEnd}";
        Directory.CreateDirectory(infoFolder);
        await File.AppendAllTextAsync(path, addition, cancellationToken);
    }

    private async ValueTask EnsureOwnAsync(GitFolders folders, string path, CancellationToken cancellationToken)
    {
        string infoFolder = Path.Combine(folders.Common, InfoFolder);
        DirectoryInfo folder = new(infoFolder);
        FileInfo file = new(path);
        bool isLinked = folder.LinkTarget is not null || file.LinkTarget is not null;
        if (isLinked || await _verifier.IsOwnAsync(folders, cancellationToken) is false)
        {
            string message = Texts.Format(Texts.GitFolderForeign, path);
            throw new DomainException(ErrorCode.InvalidInput, message);
        }
    }
}
