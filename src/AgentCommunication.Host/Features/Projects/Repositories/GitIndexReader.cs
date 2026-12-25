using System.Text;
using System.Text.RegularExpressions;
using AgentCommunication.Domain.Errors;
using AgentCommunication.Host.Resources;

namespace AgentCommunication.Host.Features.Projects.Repositories;

// partial вимагає генератор регулярних виразів (S1).
internal sealed partial class GitIndexReader : IGitIndexReader
{
    private const string IndexFile = "index";
    private const string ConfigFile = "config";
    private const string FormatGroup = "format";
    private const string SupportedFormat = "sha1";

    public async ValueTask<bool> IsTrackedAsync(
        GitFolders folders, string relativePath, CancellationToken cancellationToken)
    {
        string indexPath = Path.Combine(folders.Worktree, IndexFile);
        if (File.Exists(indexPath) is false)
        {
            return false;
        }

        bool isSupported = await HasSupportedObjectsAsync(folders, cancellationToken);
        GitIndexContent? content = isSupported ? await LoadContentAsync(indexPath, cancellationToken) : null;
        // Диски Windows і macOS типово не розрізняють регістру, тож інший регістр — той самий файл.
        bool isFound = content is not null
            && content.Paths.Select(Encoding.UTF8.GetString).Contains(relativePath, StringComparer.OrdinalIgnoreCase);
        if (isFound is false && (content is null || content.IsPartial))
        {
            // Невідоме прирівняно до «відстежується»: помилкове «ні» винесло б файл людини в коміт.
            string message = Texts.Format(Texts.GitFormatUnsupported, relativePath);
            throw new DomainException(ErrorCode.InvalidInput, message);
        }

        return isFound;
    }

    private static async ValueTask<GitIndexContent> LoadContentAsync(string indexPath, CancellationToken cancellationToken)
    {
        byte[] bytes = await File.ReadAllBytesAsync(indexPath, cancellationToken);
        try
        {
            GitIndex index = new(bytes);
            return index.ReadContent();
        }
        catch (Exception exception) when (exception is InvalidDataException or ArgumentException or IndexOutOfRangeException)
        {
            string message = Texts.Format(Texts.GitIndexUnreadable, indexPath);
            throw new DomainException(ErrorCode.InvalidInput, message);
        }
    }

    // Довжина хешу в індексі не записана: її знає лише конфігурація.
    private static async ValueTask<bool> HasSupportedObjectsAsync(GitFolders folders, CancellationToken cancellationToken)
    {
        string path = Path.Combine(folders.Common, ConfigFile);
        string config = File.Exists(path) ? await File.ReadAllTextAsync(path, cancellationToken) : string.Empty;
        Match format = MatchObjectFormat().Match(config);
        return format.Success is false
            || format.Groups[FormatGroup].Value.Equals(SupportedFormat, StringComparison.OrdinalIgnoreCase);
    }

    [GeneratedRegex(
        """^\s*(?:\[extensions\]\s*)?objectformat\s*=\s*"?(?<format>\w+)""",
        RegexOptions.IgnoreCase | RegexOptions.Multiline | RegexOptions.CultureInvariant)]
    private static partial Regex MatchObjectFormat();
}
