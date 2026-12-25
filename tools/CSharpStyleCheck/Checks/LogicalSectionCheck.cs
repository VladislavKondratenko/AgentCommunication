using CSharpStyleCheck.Checks.Functions;
using CSharpStyleCheck.Reporting;
using CSharpStyleCheck.Sources;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CSharpStyleCheck.Checks;

/// <summary>S26 (евристика): суцільне тіло без розривів або порожній рядок після кожної інструкції.</summary>
internal sealed class LogicalSectionCheck : IStyleCheck
{
    private const string Rule = "S26";
    private const int MinSolidStatements = 8;
    // Шість, а не чотири: тест із чотирьох-п'яти рядків, де Arrange / Act / Assert стоять окремо (T4), — норма.
    private const int MinScatteredStatements = 6;

    public IEnumerable<Finding> Check(SourceFile file)
    {
        IEnumerable<FunctionInfo> functions = FunctionFinder.Find(
            file.Root, FunctionKind.Method, FunctionKind.Constructor, FunctionKind.LocalFunction);
        foreach (FunctionInfo function in functions)
        {
            string? message = FindMessage(file, function);
            if (message is not null)
            {
                yield return file.CreateFinding(function.Anchor, Rule, message);
            }
        }
    }

    private static string? FindMessage(SourceFile file, FunctionInfo function)
    {
        SyntaxList<StatementSyntax> statements = function.Body?.Statements ?? default;
        if (statements.All(statement => statement is ExpressionStatementSyntax))
        {
            return null;
        }

        List<bool> gaps = FindBlankGaps(file, statements);
        if (statements.Count >= MinSolidStatements && gaps.Contains(true) is false)
        {
            return $"(евристика) `{function.Name}` має {statements.Count} інструкцій без жодного порожнього рядка між ділянками";
        }

        if (statements.Count >= MinScatteredStatements && gaps.All(gap => gap))
        {
            return $"(евристика) `{function.Name}` має порожній рядок після кожної з {statements.Count} інструкцій";
        }

        return null;
    }

    private static List<bool> FindBlankGaps(SourceFile file, SyntaxList<StatementSyntax> statements)
    {
        List<bool> gaps = [];
        for (int index = 0; index < statements.Count - 1; index++)
        {
            bool hasGap = HasBlankLineBetween(file, statements[index], statements[index + 1]);
            gaps.Add(hasGap);
        }

        return gaps;
    }

    private static bool HasBlankLineBetween(SourceFile file, StatementSyntax previous, StatementSyntax next)
    {
        int firstLine = file.GetEndLine(previous.Span) + 1;
        int lastLine = file.GetStartLine(next.Span) - 1;
        for (int line = firstLine; line <= lastLine; line++)
        {
            if (file.IsBlankLine(line))
            {
                return true;
            }
        }

        return false;
    }
}
