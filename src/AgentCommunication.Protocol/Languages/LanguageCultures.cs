using System.Globalization;

namespace AgentCommunication.Protocol.Languages;

/// <summary>Мови, які має утиліта: українська, а для будь-якої іншої — англійська (X27).</summary>
internal static class LanguageCultures
{
    private const string UkrainianName = "uk";
    private const string EnglishName = "en";

    public static CultureInfo Ukrainian { get; } = CultureInfo.GetCultureInfo(UkrainianName);
    public static CultureInfo English { get; } = CultureInfo.GetCultureInfo(EnglishName);

    public static CultureInfo FindByLanguage(string? language)
    {
        return language == UkrainianName ? Ukrainian : English;
    }

    public static CultureInfo FindSupported(CultureInfo culture)
    {
        return FindByLanguage(culture.TwoLetterISOLanguageName);
    }
}
