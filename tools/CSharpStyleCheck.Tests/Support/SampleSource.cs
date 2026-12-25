namespace CSharpStyleCheck.Tests.Support;

/// <summary>Обгортки для фрагментів: перший рядок фрагмента лишається першим рядком файлу, щоб номери рядків збігалися.</summary>
internal static class SampleSource
{
    public static string BuildClassSource(string members)
    {
        return $"class Sample {{ {members}\n}}";
    }

    public static string BuildMethodSource(string body)
    {
        return BuildClassSource($"async ValueTask Run() {{ {body}\n}}");
    }
}
