using System.Text.Json.Nodes;
using AgentCommunication.Domain.Errors;
using AgentCommunication.Host.Features.Projects.Repositories;
using AgentCommunication.Host.Resources;
using Microsoft.Extensions.Options;

namespace AgentCommunication.Host.Features.Projects.Hooks;

internal sealed class HookInstaller : IHookInstaller
{
    private readonly string _programPath;
    private readonly IHookSettingsFile _file;
    private readonly IHookSettingsEditor _editor;
    private readonly IGitFolderLocator _gitFolderLocator;
    private readonly IGitIndexReader _indexReader;
    private readonly IGitExcludeWriter _excludeWriter;

    public HookInstaller(
        IOptions<HookOptions> options,
        IHookSettingsFile file,
        IHookSettingsEditor editor,
        IGitFolderLocator gitFolderLocator,
        IGitIndexReader indexReader,
        IGitExcludeWriter excludeWriter)
    {
        _programPath = options.Value.ProgramPath;
        _file = file;
        _editor = editor;
        _gitFolderLocator = gitFolderLocator;
        _indexReader = indexReader;
        _excludeWriter = excludeWriter;
    }

    public async ValueTask<bool> HasHooksAsync(string root, CancellationToken cancellationToken)
    {
        try
        {
            JsonObject? settings = await _file.LoadAsync(root, cancellationToken);
            return settings is not null && _editor.HasCurrentHooks(settings);
        }
        catch (Exception exception) when (exception is DomainException or IOException or UnauthorizedAccessException)
        {
            // Зіпсований файл в одному репозиторії не повинен ховати від людини весь список проєктів.
            return false;
        }
    }

    public async ValueTask AddHooksAsync(string root, CancellationToken cancellationToken)
    {
        if (File.Exists(_programPath) is false)
        {
            string message = Texts.Format(Texts.HookProgramNotFound, _programPath);
            throw new DomainException(ErrorCode.Internal, message);
        }

        // Відмова через пошкоджений файл має статися до будь-яких змін у репозиторії.
        await _file.LoadAsync(root, cancellationToken);
        GitFolders folders = await GetUntrackedFoldersAsync(root, cancellationToken);
        // Спершу ігнорування: інакше після збою лишився б файл, який легко закомітити.
        await _excludeWriter.EnsureExcludedAsync(folders, HookSettingsFile.RelativePath, cancellationToken);
        await _excludeWriter.EnsureExcludedAsync(folders, HookSettingsFile.TemporaryRelativePath, cancellationToken);
        await _file.UpdateAsync(root, ReplaceHooks, cancellationToken);
    }

    public async ValueTask RemoveHooksAsync(string root, CancellationToken cancellationToken)
    {
        // Через посилання утиліта ніколи не писала, тож і прибирати там нічого.
        JsonObject? settings = _file.IsLinked(root) ? null : await _file.LoadAsync(root, cancellationToken);
        if (settings is null || _editor.HasOwnHooks(settings) is false)
        {
            return;
        }

        await GetUntrackedFoldersAsync(root, cancellationToken);
        await _file.UpdateAsync(root, _editor.RemoveHooks, cancellationToken);
    }

    private void ReplaceHooks(JsonObject settings)
    {
        if (_editor.HasCurrentHooks(settings) is false)
        {
            _editor.RemoveHooks(settings);
            _editor.AddHooks(settings);
        }
    }

    private async ValueTask<GitFolders> GetUntrackedFoldersAsync(string root, CancellationToken cancellationToken)
    {
        GitFolders? folders = await _gitFolderLocator.FindGitFoldersAsync(root, cancellationToken);
        if (folders is null)
        {
            string missingMessage = Texts.Format(Texts.RepositoryNotFound, root);
            throw new DomainException(ErrorCode.InvalidInput, missingMessage);
        }

        bool isTracked = await _indexReader.IsTrackedAsync(folders, HookSettingsFile.RelativePath, cancellationToken);
        string trackedMessage = Texts.Format(Texts.HookSettingsTracked, HookSettingsFile.RelativePath);
        return isTracked ? throw new DomainException(ErrorCode.InvalidInput, trackedMessage) : folders;
    }
}
