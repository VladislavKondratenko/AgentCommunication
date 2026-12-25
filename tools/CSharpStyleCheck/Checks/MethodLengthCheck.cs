using CSharpStyleCheck.Checks.Functions;
using CSharpStyleCheck.Reporting;
using CSharpStyleCheck.Sources;
using Microsoft.CodeAnalysis.Text;

namespace CSharpStyleCheck.Checks;

/// <summary>S11: метод довший за 30 рядків; довжина — від рядка сигнатури до закривної дужки включно.</summary>
internal sealed class MethodLengthCheck : IStyleCheck
{
    private const string Rule = "S11";
    private const int MaxLines = 30;

    public IEnumerable<Finding> Check(SourceFile file)
    {
        IEnumerable<FunctionInfo> functions = FunctionFinder.Find(
            file.Root, FunctionKind.Method, FunctionKind.Constructor, FunctionKind.LocalFunction);
        foreach (FunctionInfo function in functions)
        {
            int lineCount = CountLines(file, function);
            if (lineCount > MaxLines)
            {
                string message = $"метод `{function.Name}` має {lineCount} рядків, ліміт {MaxLines}";
                yield return file.CreateFinding(function.Anchor, Rule, message);
            }
        }
    }

    private static int CountLines(SourceFile file, FunctionInfo function)
    {
        TextSpan signature = new(function.SignatureStart, 0);
        int firstLine = file.GetStartLine(signature);
        int lastLine = file.GetEndLine(function.Node.Span);
        return lastLine - firstLine + 1;
    }
}
