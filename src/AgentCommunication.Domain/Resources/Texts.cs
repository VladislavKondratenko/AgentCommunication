using System.Globalization;
using System.Resources;

namespace AgentCommunication.Domain.Resources;

/// <summary>Тексти для людини мовою <see cref="CultureInfo.CurrentUICulture"/>; запасна — англійська (X27).</summary>
internal static class Texts
{
    private static readonly ResourceManager Manager = new(typeof(Texts));

    public static string SummaryEmpty => ReadText(nameof(SummaryEmpty));
    public static string ContextTooLong => ReadText(nameof(ContextTooLong));
    public static string ZoneEmpty => ReadText(nameof(ZoneEmpty));
    public static string BranchEmpty => ReadText(nameof(BranchEmpty));
    public static string ClosingKindMissing => ReadText(nameof(ClosingKindMissing));
    public static string ZonePathInvalid => ReadText(nameof(ZonePathInvalid));
    public static string ZonePathMasked => ReadText(nameof(ZonePathMasked));
    public static string ItemHasComma => ReadText(nameof(ItemHasComma));

    public static string FormatText(string template, object value)
    {
        return string.Format(CultureInfo.InvariantCulture, template, value);
    }

    private static string ReadText(string key)
    {
        return Manager.GetString(key, CultureInfo.CurrentUICulture)
            ?? throw new InvalidOperationException($"Text resource is missing: {key}.");
    }
}
