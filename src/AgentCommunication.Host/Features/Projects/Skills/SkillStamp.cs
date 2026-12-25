using System.Security.Cryptography;
using System.Text;

namespace AgentCommunication.Host.Features.Projects.Skills;

/// <summary>
/// Останній рядок установленого скіла: позначка утиліти з хешем тексту над нею. Хеш відрізняє стару версію, яку можна
/// замінити, від файла, який правила людина.
/// </summary>
internal static class SkillStamp
{
    private const string Mark = "<!-- installed by agentcomm, sha256:";
    private const string MarkEnd = " -->";
    private const string LineEnd = "\n";
    private const string WindowsLineEnd = "\r\n";

    public static string BuildText(string source)
    {
        string body = $"{NormalizeText(source)}{LineEnd}";
        byte[] content = Encoding.UTF8.GetBytes(body);
        byte[] hash = SHA256.HashData(content);
        return $"{body}{Mark}{Convert.ToHexStringLower(hash)}{MarkEnd}{LineEnd}";
    }

    public static SkillState FindState(string? installedText)
    {
        int markStart = installedText?.LastIndexOf(Mark, StringComparison.Ordinal) ?? -1;
        if (installedText is null || markStart < 0)
        {
            return installedText is null ? SkillState.None : SkillState.Foreign;
        }

        string expected = BuildText(installedText[..markStart]);
        return IsSameText(installedText, expected) ? SkillState.Intact : SkillState.Edited;
    }

    // Редактор міг лише змінити кінці рядків чи дописати порожній рядок: для людини це той самий текст.
    public static bool IsSameText(string first, string second)
    {
        return NormalizeText(first) == NormalizeText(second);
    }

    private static string NormalizeText(string text)
    {
        return text.Replace(WindowsLineEnd, LineEnd).TrimEnd();
    }
}
