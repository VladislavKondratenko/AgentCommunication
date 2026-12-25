using System.Text;
using AgentCommunication.Domain.Errors;
using AgentCommunication.Host.Resources;

namespace AgentCommunication.Host.Features.Projects.Skills;

internal sealed class SkillFile : ISkillFile
{
    public const string RelativePath = $"{RelativeFolder}/SKILL.md";
    public const string TemporaryRelativePath = $"{RelativePath}.agentcomm.tmp";

    private const string RelativeFolder = $"{SkillsFolder}/agentcomm";
    private const string SkillsFolder = $"{ClaudeFolder}/skills";
    private const string ClaudeFolder = ".claude";

    private static readonly string[] CheckedPaths = [ClaudeFolder, SkillsFolder, RelativeFolder, RelativePath];

    public bool IsLinked(string root)
    {
        return CheckedPaths.Select(x => new DirectoryInfo(Path.Combine(root, x))).Any(x => x.LinkTarget is not null);
    }

    public async ValueTask<string?> FindTextAsync(string root, CancellationToken cancellationToken)
    {
        if (IsLinked(root))
        {
            string message = Texts.Format(Texts.SkillLinked, RelativePath);
            throw new DomainException(ErrorCode.InvalidInput, message);
        }

        string path = Path.Combine(root, RelativePath);
        return File.Exists(path) ? await File.ReadAllTextAsync(path, cancellationToken) : null;
    }

    public async ValueTask ReplaceAsync(SkillChange change, CancellationToken cancellationToken)
    {
        string root = change.Folders.Root;
        string path = Path.Combine(root, RelativePath);
        string temporaryPath = Path.Combine(root, TemporaryRelativePath);
        await EnsureUnchangedAsync(change, cancellationToken);
        try
        {
            if (change.NewText is null)
            {
                File.Delete(path);
                return;
            }

            await WriteTemporaryAsync(temporaryPath, change.NewText, cancellationToken);
            // Людина могла зберегти свою правку, доки писався тимчасовий файл.
            await EnsureUnchangedAsync(change, cancellationToken);
            File.Move(temporaryPath, path, overwrite: true);
        }
        finally
        {
            CleanFolder(root);
        }
    }

    private async ValueTask EnsureUnchangedAsync(SkillChange change, CancellationToken cancellationToken)
    {
        string? currentText = await FindTextAsync(change.Folders.Root, cancellationToken);
        if (currentText != change.PreviousText)
        {
            string message = Texts.Format(Texts.FileBusy, RelativePath);
            throw new DomainException(ErrorCode.InvalidInput, message);
        }
    }

    private static async ValueTask WriteTemporaryAsync(string temporaryPath, string text, CancellationToken cancellationToken)
    {
        string folder = Path.GetDirectoryName(temporaryPath) ?? temporaryPath;
        Directory.CreateDirectory(folder);
        // Видалити й створити наново: у репозиторії під цією назвою могло б лежати посилання назовні.
        File.Delete(temporaryPath);

        await using FileStream stream = new(temporaryPath, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        byte[] content = Encoding.UTF8.GetBytes(text);
        await stream.WriteAsync(content, cancellationToken);
        stream.Flush(flushToDisk: true);
    }

    // Теку .claude/skills лишаємо: невідомо, чи її створила утиліта.
    private static void CleanFolder(string root)
    {
        DirectoryInfo folder = new(Path.Combine(root, RelativeFolder));
        if (folder.Exists is false)
        {
            return;
        }

        try
        {
            File.Delete(Path.Combine(root, TemporaryRelativePath));
            if (folder.EnumerateFileSystemInfos().Any() is false)
            {
                folder.Delete();
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // Порожня тека, відкрита в іншій програмі, нічого не псує, а сама зміна вже відбулася або має власну помилку.
        }
    }
}
