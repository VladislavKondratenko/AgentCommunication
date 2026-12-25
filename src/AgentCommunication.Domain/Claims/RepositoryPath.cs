using AgentCommunication.Domain.Messages;

namespace AgentCommunication.Domain.Claims;

/// <summary>Шлях від кореня репозиторію: єдиний вигляд для порівняння зон (X7).</summary>
internal static class RepositoryPath
{
    private const string Root = ".";
    private const string CurrentSegment = ".";
    private const string ParentSegment = "..";
    private const char Separator = '/';
    private const char WindowsSeparator = '\\';
    private const char DriveSeparator = ':';

    private static readonly string[] TrailingMasks = ["/**", "/*"];
    private static readonly char[] MaskSymbols = ['*', '?'];

    /// <summary>Повертає <c>null</c>, якщо шлях порожній, абсолютний із диском або виходить за корінь.</summary>
    public static string? Normalize(string path)
    {
        string unified = SingleLineText.NormalizeSpaces(path).Replace(WindowsSeparator, Separator);
        if (unified.Length == 0 || unified.Contains(DriveSeparator))
        {
            return null;
        }

        string folder = RemoveTrailingMasks(unified);
        StringSplitOptions options = StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries;
        List<string> segments = [];
        foreach (string segment in folder.Split(Separator, options).Where(x => x != CurrentSegment))
        {
            if (segment != ParentSegment)
            {
                segments.Add(segment);
                continue;
            }

            if (segments.Count == 0)
            {
                return null;
            }

            segments.RemoveAt(segments.Count - 1);
        }

        return segments.Count == 0 ? Root : string.Join(Separator, segments);
    }

    public static IReadOnlyList<string> NormalizeAll(IEnumerable<string> paths)
    {
        return [.. paths.Select(Normalize).OfType<string>().Distinct(StringComparer.OrdinalIgnoreCase)];
    }

    /// <summary>Обидва шляхи вже нормалізовані; збіг лише за цілими сегментами.</summary>
    public static bool IsCovering(string folder, string path)
    {
        return folder == Root
            || path.Equals(folder, StringComparison.OrdinalIgnoreCase)
            || path.StartsWith($"{folder}{Separator}", StringComparison.OrdinalIgnoreCase);
    }

    public static bool HasMask(string path)
    {
        return path.IndexOfAny(MaskSymbols) >= 0;
    }

    // «src/Foo/**» означає саму теку: вона й так охоплює все вкладене.
    private static string RemoveTrailingMasks(string path)
    {
        string trimmed = path.TrimEnd(Separator);
        string? mask = TrailingMasks.FirstOrDefault(x => trimmed.EndsWith(x, StringComparison.Ordinal));

        return mask is null ? trimmed : RemoveTrailingMasks(trimmed[..^mask.Length]);
    }
}
