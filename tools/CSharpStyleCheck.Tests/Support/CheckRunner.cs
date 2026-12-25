using CSharpStyleCheck;
using CSharpStyleCheck.Checks;
using CSharpStyleCheck.Reporting;

namespace CSharpStyleCheck.Tests.Support;

/// <summary>Проганяє одну перевірку над текстом і повертає знахідки як `ПРАВИЛО:рядок` через кому.</summary>
internal static class CheckRunner
{
    private const string DefaultPath = "Sample.cs";
    private const string Separator = ",";

    public static string Format(IStyleCheck check, string source)
    {
        return Format(check, source, DefaultPath);
    }

    public static string Format(IStyleCheck check, string source, string path)
    {
        StyleRunner runner = new([check]);
        List<Finding> findings = runner.CheckSource(source, path);
        IEnumerable<string> cells = findings
            .OrderBy(finding => finding.Line)
            .ThenBy(finding => finding.Rule, StringComparer.Ordinal)
            .Select(finding => $"{finding.Rule}:{finding.Line}");
        return string.Join(Separator, cells);
    }
}
