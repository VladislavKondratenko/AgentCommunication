using System.Text.Json.Nodes;
using AgentCommunication.Domain.Errors;
using AgentCommunication.Host.Features.Projects.Repositories;
using AgentCommunication.Host.Features.Projects.Skills;
using AgentCommunication.Host.Resources;
using Microsoft.Extensions.Options;

namespace AgentCommunication.Host.Features.Projects.Hooks;

internal sealed class HookInstaller : IHookInstaller, IDisposable
{
    private const int SingleWriter = 1;

    private readonly string _programPath;
    private readonly IHookSettingsFile _file;
    private readonly IHookSettingsEditor _editor;
    private readonly IUntrackedFileGuard _guard;
    private readonly IGitExcludeWriter _excludeWriter;
    private readonly ISkillInstaller _skillInstaller;
    // Оновлення скіла на старті йде поруч із вікном: без черги воно могло б повернути скіл, щойно вимкнений людиною.
    private readonly SemaphoreSlim _writeGate = new(SingleWriter, SingleWriter);

    public HookInstaller(
        IOptions<HookOptions> options,
        IHookSettingsFile file,
        IHookSettingsEditor editor,
        IUntrackedFileGuard guard,
        IGitExcludeWriter excludeWriter,
        ISkillInstaller skillInstaller)
    {
        _programPath = options.Value.ProgramPath;
        _file = file;
        _editor = editor;
        _guard = guard;
        _excludeWriter = excludeWriter;
        _skillInstaller = skillInstaller;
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

    public ValueTask AddHooksAsync(string root, CancellationToken cancellationToken)
    {
        return RunAloneAsync(token => AddHooksCoreAsync(root, token), cancellationToken);
    }

    public ValueTask RemoveHooksAsync(string root, CancellationToken cancellationToken)
    {
        return RunAloneAsync(token => RemoveHooksCoreAsync(root, token), cancellationToken);
    }

    public ValueTask RestoreHooksAsync(string root, CancellationToken cancellationToken)
    {
        return RunAloneAsync(token => RestoreHooksCoreAsync(root, token), cancellationToken);
    }

    public ValueTask UpdateAsync(string root, CancellationToken cancellationToken)
    {
        return RunAloneAsync(token => UpdateCoreAsync(root, token), cancellationToken);
    }

    public void Dispose()
    {
        _writeGate.Dispose();
    }

    private async ValueTask AddHooksCoreAsync(string root, CancellationToken cancellationToken)
    {
        EnsureProgramExists();

        // Усі відмови мають статися до будь-яких змін у репозиторії.
        await _file.LoadAsync(root, cancellationToken);
        GitFolders folders = await _guard.GetFoldersAsync(root, HookSettingsFile.RelativePath, cancellationToken);
        SkillChange? skillChange = await _skillInstaller.FindInstallChangeAsync(root, cancellationToken);

        await _skillInstaller.ApplyAsync(skillChange, token => WriteHooksAsync(folders, token), cancellationToken);
    }

    private async ValueTask RemoveHooksCoreAsync(string root, CancellationToken cancellationToken)
    {
        // Через посилання утиліта ніколи не писала, тож і прибирати там нічого.
        JsonObject? settings = _file.IsLinked(root) ? null : await _file.LoadAsync(root, cancellationToken);
        bool hasHooks = settings is not null && _editor.HasOwnHooks(settings);
        if (hasHooks)
        {
            await _guard.GetFoldersAsync(root, HookSettingsFile.RelativePath, cancellationToken);
        }

        SkillChange? skillChange = await _skillInstaller.FindRemovalChangeAsync(root, cancellationToken);
        await _skillInstaller.ApplyAsync(skillChange, RemoveSettingsAsync, cancellationToken);

        ValueTask RemoveSettingsAsync(CancellationToken token) =>
            hasHooks ? _file.UpdateAsync(root, _editor.RemoveHooks, token) : ValueTask.CompletedTask;
    }

    private async ValueTask RestoreHooksCoreAsync(string root, CancellationToken cancellationToken)
    {
        GitFolders folders = await _guard.GetFoldersAsync(root, HookSettingsFile.RelativePath, cancellationToken);
        await WriteHooksAsync(folders, cancellationToken);
        await WriteSkillAsync(root, cancellationToken);
    }

    private async ValueTask UpdateCoreAsync(string root, CancellationToken cancellationToken)
    {
        JsonObject? settings = await _file.LoadAsync(root, cancellationToken);
        if (settings is null || _editor.HasOwnHooks(settings) is false || IsOtherCopy(settings))
        {
            return;
        }

        if (_editor.HasLatestHooks(settings) is false)
        {
            EnsureProgramExists();
            GitFolders folders = await _guard.GetFoldersAsync(root, HookSettingsFile.RelativePath, cancellationToken);
            await WriteHooksAsync(folders, cancellationToken);
        }

        await WriteSkillAsync(root, cancellationToken);
    }

    // Дві копії утиліти на одному комп'ютері інакше по черзі переписували б хуки одна одної.
    private bool IsOtherCopy(JsonObject settings)
    {
        return _editor.ListPrograms(settings).Any(path => path != _programPath && File.Exists(path));
    }

    private void EnsureProgramExists()
    {
        if (File.Exists(_programPath) is false)
        {
            string message = Texts.Format(Texts.HookProgramNotFound, _programPath);
            throw new DomainException(ErrorCode.Internal, message);
        }
    }

    private async ValueTask WriteSkillAsync(string root, CancellationToken cancellationToken)
    {
        SkillChange? change = await _skillInstaller.FindInstallChangeAsync(root, cancellationToken);
        await _skillInstaller.ApplyAsync(change, _ => ValueTask.CompletedTask, cancellationToken);
    }

    private async ValueTask WriteHooksAsync(GitFolders folders, CancellationToken cancellationToken)
    {
        // Спершу ігнорування: інакше після збою лишився б файл, який легко закомітити.
        await _excludeWriter.EnsureExcludedAsync(folders, HookSettingsFile.RelativePath, cancellationToken);
        await _excludeWriter.EnsureExcludedAsync(folders, HookSettingsFile.TemporaryRelativePath, cancellationToken);
        await _file.UpdateAsync(folders.Root, ReplaceHooks, cancellationToken);
    }

    private void ReplaceHooks(JsonObject settings)
    {
        if (_editor.HasLatestHooks(settings) is false)
        {
            _editor.RemoveHooks(settings);
            _editor.AddHooks(settings);
        }
    }

    private async ValueTask RunAloneAsync(Func<CancellationToken, ValueTask> action, CancellationToken cancellationToken)
    {
        await _writeGate.WaitAsync(cancellationToken);
        try
        {
            await action(cancellationToken);
        }
        finally
        {
            _writeGate.Release();
        }
    }
}
