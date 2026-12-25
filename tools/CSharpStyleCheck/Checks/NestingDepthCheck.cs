using CSharpStyleCheck.Checks.Functions;
using CSharpStyleCheck.Reporting;
using CSharpStyleCheck.Sources;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CSharpStyleCheck.Checks;

/// <summary>S12: вкладеність блоків керування не глибша за 2; switch-вираз не рахується, `else if` лишається на своєму рівні.</summary>
internal sealed class NestingDepthCheck : IStyleCheck
{
    private const string Rule = "S12";
    private const int MaxDepth = 2;

    public IEnumerable<Finding> Check(SourceFile file)
    {
        IEnumerable<FunctionInfo> functions = FunctionFinder.Find(
            file.Root,
            FunctionKind.Method,
            FunctionKind.Constructor,
            FunctionKind.LocalFunction,
            FunctionKind.Accessor,
            FunctionKind.Lambda);
        foreach (FunctionInfo function in functions)
        {
            StatementSyntax? deep = function.Body is null ? null : FindDeepStatement(function.Body, 0);
            if (deep is not null)
            {
                string message = $"у `{function.Name}` вкладеність блоків керування глибша за {MaxDepth}";
                yield return file.CreateFinding(deep, Rule, message);
            }
        }
    }

    private static StatementSyntax? FindDeepStatement(SyntaxNode container, int depth)
    {
        foreach (StatementSyntax statement in ListChildStatements(container))
        {
            int innerDepth = IsControlBlock(statement) ? depth + 1 : depth;
            if (innerDepth > MaxDepth)
            {
                return statement;
            }

            StatementSyntax? deeper = FindDeepStatement(statement, innerDepth);
            if (deeper is not null)
            {
                return deeper;
            }
        }

        return null;
    }

    private static IEnumerable<StatementSyntax> ListChildStatements(SyntaxNode container)
    {
        return container.ChildNodes().SelectMany(ListStatementsOf);
    }

    private static IEnumerable<StatementSyntax> ListStatementsOf(SyntaxNode child)
    {
        return child switch
        {
            LocalFunctionStatementSyntax => [],
            StatementSyntax statement => [statement],
            ElseClauseSyntax or CatchClauseSyntax or FinallyClauseSyntax or SwitchSectionSyntax => ListChildStatements(child),
            _ => [],
        };
    }

    private static bool IsControlBlock(StatementSyntax statement)
    {
        return statement switch
        {
            IfStatementSyntax ifStatement => ifStatement.Parent is not ElseClauseSyntax,
            ForStatementSyntax or ForEachStatementSyntax or ForEachVariableStatementSyntax => true,
            WhileStatementSyntax or DoStatementSyntax or UsingStatementSyntax => true,
            TryStatementSyntax or LockStatementSyntax or SwitchStatementSyntax => true,
            _ => false,
        };
    }
}
