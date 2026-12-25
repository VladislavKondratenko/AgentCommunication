using System.Text.RegularExpressions;

namespace AgentCommunication.Host.Features.Projects.Repositories;

// partial вимагає генератор регулярних виразів (S1).
internal sealed partial class OriginParser : IOriginParser
{
    private const char LineSeparator = '\n';
    private const string RemoteSection = "remote";
    private const string OriginName = "origin";
    private const string SectionGroup = "section";
    private const string NameGroup = "name";
    private const string RestGroup = "rest";
    private const string UrlGroup = "url";

    public string? FindRepositoryName(string gitConfig)
    {
        string? url = FindOriginUrl(gitConfig);
        if (url is null)
        {
            return null;
        }

        Match match = MatchAddress().Match(url);
        return match.Success ? match.Groups[NameGroup].Value : null;
    }

    private static string? FindOriginUrl(string gitConfig)
    {
        bool isInOrigin = false;
        foreach (string line in gitConfig.Split(LineSeparator))
        {
            Match section = MatchSection().Match(line);
            isInOrigin = section.Success ? IsOrigin(section) : isInOrigin;

            // Git дозволяє перший параметр у тому ж рядку, що й заголовок секції.
            string setting = section.Success ? section.Groups[RestGroup].Value : line;
            Match url = MatchUrl().Match(setting);
            if (isInOrigin && url.Success)
            {
                return url.Groups[UrlGroup].Value;
            }
        }

        return null;
    }

    private static bool IsOrigin(Match section)
    {
        bool isRemote = section.Groups[SectionGroup].Value.Equals(RemoteSection, StringComparison.OrdinalIgnoreCase);
        return isRemote && section.Groups[NameGroup].Value == OriginName;
    }

    [GeneratedRegex("""^\s*\[\s*(?<section>[\w.-]+)(?:\s+"(?<name>[^"]*)")?\s*\](?<rest>.*)$""", RegexOptions.CultureInvariant)]
    private static partial Regex MatchSection();

    [GeneratedRegex("""^\s*url\s*=\s*"?(?<url>[^"\s#;]+)""", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex MatchUrl();

    // Для ssh вузол не звіряється з github.com: у кого кілька акаунтів, той має псевдонім на зразок github-work. Для
    // https псевдонімів немає, а однакова назва owner/repo на іншому сервері — інший репозиторій.
    // Однолітерний вузол відкинуто, бо це диск Windows, а не адреса.
    [GeneratedRegex(
        """^(?:(?:https?|git)://(?:[^@/]+@)?(?:www\.)?github\.com(?::\d+)?/|ssh://[^/]+/|(?:[^@/:]+@)?[^@/:]{2,}:/?)(?<name>[A-Za-z0-9_.-]+/[A-Za-z0-9_.-]+?)(?:\.git)?/?$""",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex MatchAddress();
}
