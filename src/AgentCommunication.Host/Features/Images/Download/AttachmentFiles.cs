using System.Globalization;
using System.Text.RegularExpressions;
using AgentCommunication.Domain.Errors;
using AgentCommunication.Host.Features.Images.Formats;
using AgentCommunication.Host.Resources;
using AgentCommunication.Telegram;

namespace AgentCommunication.Host.Features.Images.Download;

/// <summary>Файли теки тимчасових вкладень: назви, пошук своїх серед чужих, запис і стирання. Черги звернень тут немає.</summary>
// partial вимагає генератор регулярних виразів (S1).
internal sealed partial class AttachmentFiles
{
    // Серед файлів бувають секрети (X59): іншим користувачам комп'ютера їх читати не слід.
    private const UnixFileMode OwnerOnly = UnixFileMode.UserRead | UnixFileMode.UserWrite;
    private const string TemporarySuffix = ".tmp";
    private const string Extensions =
        $"{ImageFormats.PngExtension}|{ImageFormats.JpegExtension}|{ImageFormats.WebpExtension}|{AttachmentExtensions.File}";

    private readonly string _path;

    public AttachmentFiles(string path)
    {
        _path = path;
    }

    public void EnsureNotLinked()
    {
        DirectoryInfo folder = new(_path);
        if (folder.LinkTarget is not null)
        {
            string message = Texts.Format(Texts.Images_FolderLinked, _path);
            throw new DomainException(ErrorCode.InvalidInput, message);
        }
    }

    public string BuildPath(AttachmentQuery attachment, string extension)
    {
        string prefix = BuildPrefix(attachment.GroupId, attachment.MessageId);
        return Path.Combine(_path, $"{prefix}{extension}");
    }

    /// <summary>Файли повідомлення, хоч би що в ньому було: під час редагування зображення міняють і на файл.</summary>
    public IReadOnlyList<FileInfo> FindMessageFiles(long groupId, long messageId)
    {
        string prefix = BuildPrefix(groupId, messageId);
        return [.. FindOwnFiles().Where(x => x.Name.StartsWith(prefix, StringComparison.Ordinal))];
    }

    /// <summary>Спершу найдавніші за зверненням.</summary>
    public IReadOnlyList<FileInfo> FindOwnFiles()
    {
        DirectoryInfo folder = new(_path);
        if (folder.Exists is false || folder.LinkTarget is not null)
        {
            return [];
        }

        return
        [
            .. folder.EnumerateFiles()
                .Where(x => MatchOwnName().IsMatch(x.Name) && x.LinkTarget is null)
                .OrderBy(x => x.LastWriteTimeUtc)
                .ThenBy(x => x.Name, StringComparer.Ordinal),
        ];
    }

    public static async ValueTask WriteAsync(FileInfo file, DownloadedAttachment attachment, CancellationToken cancellationToken)
    {
        string temporaryPath = $"{file.FullName}{TemporarySuffix}";
        // Видалити й створити наново: під цією назвою могло б лежати посилання назовні.
        File.Delete(temporaryPath);
        await using (FileStream stream = OpenNewFile(temporaryPath))
        {
            await stream.WriteAsync(attachment.Content, cancellationToken);
        }

        File.Move(temporaryPath, file.FullName, overwrite: true);
    }

    public static bool TryDelete(FileInfo file)
    {
        try
        {
            File.Delete(file.FullName);
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    private static string BuildPrefix(long groupId, long messageId)
    {
        return string.Create(CultureInfo.InvariantCulture, $"{groupId}_{messageId}.");
    }

    private static FileStream OpenNewFile(string path)
    {
        FileStreamOptions options = new()
        {
            Mode = FileMode.CreateNew,
            Access = FileAccess.Write,
            Share = FileShare.None,
            // Без цього FileStream лише вдає асинхронність і блокує потік пулу.
            Options = FileOptions.Asynchronous,
        };
        if (OperatingSystem.IsWindows())
        {
            return new(path, options);
        }

        options.UnixCreateMode = OwnerOnly;
        return new(path, options);
    }

    [GeneratedRegex($@"^-?[0-9]+_-?[0-9]+\.({Extensions})(\.tmp)?\z", RegexOptions.CultureInvariant)]
    private static partial Regex MatchOwnName();
}
