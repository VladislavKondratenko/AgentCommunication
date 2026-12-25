using CSharpStyleCheck.Checks;
using CSharpStyleCheck.Reporting;
using CSharpStyleCheck.Sources;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace CSharpStyleCheck;

/// <summary>Читає файли, будує синтаксичні дерева й проганяє всі перевірки.</summary>
internal sealed class StyleRunner
{
    private const string ReadErrorRule = "IO";

    private readonly IReadOnlyList<IStyleCheck> _checks;

    public StyleRunner(IReadOnlyList<IStyleCheck> checks)
    {
        _checks = checks;
    }

    public List<Finding> Run(IReadOnlyList<string> files, string baseDirectory)
    {
        List<Finding> findings = [];
        foreach (string file in files)
        {
            string displayPath = PathDisplay.Format(file, baseDirectory);
            findings.AddRange(CheckFile(file, displayPath));
        }

        findings.Sort(CompareFindings);
        return findings;
    }

    public List<Finding> CheckSource(string source, string displayPath)
    {
        SyntaxTree tree = CSharpSyntaxTree.ParseText(source);
        SourceFile file = new(displayPath, tree);
        return [.. _checks.SelectMany(check => check.Check(file))];
    }

    private List<Finding> CheckFile(string file, string displayPath)
    {
        try
        {
            string source = File.ReadAllText(file);
            return CheckSource(source, displayPath);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            Finding finding = new() { Path = displayPath, Line = 1, Rule = ReadErrorRule, Message = $"файл не читається: {error.Message}" };
            return [finding];
        }
    }

    private static int CompareFindings(Finding left, Finding right)
    {
        int byPath = string.CompareOrdinal(left.Path, right.Path);
        if (byPath != 0)
        {
            return byPath;
        }

        int byLine = left.Line.CompareTo(right.Line);
        if (byLine != 0)
        {
            return byLine;
        }

        int byRule = string.CompareOrdinal(left.Rule, right.Rule);
        return byRule != 0 ? byRule : string.CompareOrdinal(left.Message, right.Message);
    }
}
