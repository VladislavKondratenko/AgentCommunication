using System.Globalization;
using AgentCommunication.Desktop.Resources;

namespace AgentCommunication.Desktop.Features.Projects.Groups;

/// <summary>«1 учасник», «3 учасники», «18 учасників»; англійською — «1 member», «3 members».</summary>
internal static class MemberCountText
{
    private const string UkrainianCode = "uk";
    private const int Single = 1;
    private const int TensBase = 10;
    private const int HundredsBase = 100;

    public static string Format(int memberCount)
    {
        bool isUkrainian = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == UkrainianCode;
        return isUkrainian ? FormatUkrainian(memberCount) : FormatEnglish(memberCount);
    }

    // Форма залежить від останньої цифри, крім 11–14: «21 учасник», але «11 учасників».
    private static string FormatUkrainian(int memberCount)
    {
        int lastDigit = memberCount % TensBase;
        int lastTwoDigits = memberCount % HundredsBase;
        return (lastDigit, lastTwoDigits) switch
        {
            (_, >= 11 and <= 14) => Texts.FormatMemberCountMany(memberCount),
            (1, _) => Texts.FormatMemberCountOne(memberCount),
            ( >= 2 and <= 4, _) => Texts.FormatMemberCountFew(memberCount),
            _ => Texts.FormatMemberCountMany(memberCount),
        };
    }

    private static string FormatEnglish(int memberCount)
    {
        return memberCount == Single ? Texts.FormatMemberCountOne(memberCount) : Texts.FormatMemberCountMany(memberCount);
    }
}
