using AgentCommunication.Domain.Errors;
using AgentCommunication.Host.Features.Projects.Repositories;
using AgentCommunication.Host.Resources;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AgentCommunication.Host.Features.Projects.Skills;

internal sealed class SkillInstaller : ISkillInstaller
{
    private readonly string _sourcePath;
    private readonly ISkillFile _file;
    private readonly IUntrackedFileGuard _guard;
    private readonly IGitExcludeWriter _excludeWriter;
    private readonly ILogger<SkillInstaller> _logger;

    public SkillInstaller(
        IOptions<SkillOptions> options,
        ISkillFile file,
        IUntrackedFileGuard guard,
        IGitExcludeWriter excludeWriter,
        ILogger<SkillInstaller> logger)
    {
        _sourcePath = options.Value.SourcePath;
        _file = file;
        _guard = guard;
        _excludeWriter = excludeWriter;
        _logger = logger;
    }

    public async ValueTask<SkillChange?> FindInstallChangeAsync(string root, CancellationToken cancellationToken)
    {
        string newText = await BuildNewTextAsync(cancellationToken);
        string? installedText = await _file.FindTextAsync(root, cancellationToken);
        SkillState state = SkillStamp.FindState(installedText);
        if (state == SkillState.Foreign)
        {
            string message = Texts.Format(Texts.SkillForeign, SkillFile.RelativePath);
            throw new DomainException(ErrorCode.InvalidInput, message);
        }

        GitFolders folders = await _guard.GetFoldersAsync(root, SkillFile.RelativePath, cancellationToken);
        bool isCurrent = installedText is not null && SkillStamp.IsSameText(installedText, newText);
        return isCurrent || state == SkillState.Edited
            ? null
            : new() { Folders = folders, PreviousText = installedText, NewText = newText };
    }

    public async ValueTask<SkillChange?> FindRemovalChangeAsync(string root, CancellationToken cancellationToken)
    {
        // Через посилання утиліта ніколи не писала, тож і прибирати там нічого.
        string? installedText = _file.IsLinked(root) ? null : await _file.FindTextAsync(root, cancellationToken);
        if (SkillStamp.FindState(installedText) != SkillState.Intact)
        {
            return null;
        }

        GitFolders folders = await _guard.GetFoldersAsync(root, SkillFile.RelativePath, cancellationToken);
        return new() { Folders = folders, PreviousText = installedText };
    }

    public async ValueTask ApplyAsync(
        SkillChange? change, Func<CancellationToken, ValueTask> continueAsync, CancellationToken cancellationToken)
    {
        if (change is null)
        {
            await continueAsync(cancellationToken);
            return;
        }

        await ReplaceAsync(change, cancellationToken);
        try
        {
            await continueAsync(cancellationToken);
        }
        catch
        {
            await RestoreAsync(change);
            throw;
        }
    }

    private async ValueTask ReplaceAsync(SkillChange change, CancellationToken cancellationToken)
    {
        if (change.NewText is not null)
        {
            // Спершу ігнорування: інакше після збою лишився б файл, який легко закомітити.
            await _excludeWriter.EnsureExcludedAsync(change.Folders, SkillFile.RelativePath, cancellationToken);
            await _excludeWriter.EnsureExcludedAsync(change.Folders, SkillFile.TemporaryRelativePath, cancellationToken);
        }

        await _file.ReplaceAsync(change, cancellationToken);
    }

    // Без токена: скасований запит теж не повинен лишити зміну наполовину.
    private async ValueTask RestoreAsync(SkillChange change)
    {
        SkillChange reversed = change with { PreviousText = change.NewText, NewText = change.PreviousText };
        try
        {
            await ReplaceAsync(reversed, CancellationToken.None);
        }
        catch (Exception exception)
        {
            // Людині важливіша причина, чому зміна не вдалася; ця помилка її сховала б.
            _logger.LogError(exception, "Не вдалося повернути попередній стан скіла");
        }
    }

    private async ValueTask<string> BuildNewTextAsync(CancellationToken cancellationToken)
    {
        if (File.Exists(_sourcePath) is false)
        {
            string message = Texts.Format(Texts.SkillSourceNotFound, _sourcePath);
            throw new DomainException(ErrorCode.Internal, message);
        }

        string source = await File.ReadAllTextAsync(_sourcePath, cancellationToken);
        return SkillStamp.BuildText(source);
    }
}
