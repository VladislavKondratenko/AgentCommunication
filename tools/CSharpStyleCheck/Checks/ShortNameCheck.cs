using CSharpStyleCheck.Reporting;
using CSharpStyleCheck.Sources;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CSharpStyleCheck.Checks;

/// <summary>
/// C1: локальна змінна, параметр чи поле з назвою в одну літеру; винятки — `_`, змінна `for`, однорядкова лямбда-вираз
/// і параметри `x` / `y` методу `Compare` у типі, що реалізує `IComparer&lt;T&gt;` (конвенція .NET).
/// </summary>
internal sealed class ShortNameCheck : IStyleCheck
{
    private const string Rule = "C1";
    private const string Discard = "_";
    private const string CompareMethodName = "Compare";
    private const string ComparerInterfaceName = "IComparer";

    public IEnumerable<Finding> Check(SourceFile file)
    {
        IEnumerable<SyntaxToken> names = file.Root.DescendantNodes().SelectMany(node => ListDeclaredNames(file, node));
        foreach (SyntaxToken name in names)
        {
            if (name.Text.Length == 1 && name.Text != Discard)
            {
                string message = $"назва `{name.Text}` закоротка: назви за змістом";
                yield return file.CreateFinding(name, Rule, message);
            }
        }
    }

    private static IEnumerable<SyntaxToken> ListDeclaredNames(SourceFile file, SyntaxNode node)
    {
        return node switch
        {
            VariableDeclaratorSyntax declarator => ListDeclaratorName(declarator),
            ForEachStatementSyntax loop => [loop.Identifier],
            SingleVariableDesignationSyntax designation => [designation.Identifier],
            CatchDeclarationSyntax declaration => [declaration.Identifier],
            ParameterSyntax parameter => ListParameterName(file, parameter),
            _ => [],
        };
    }

    private static IEnumerable<SyntaxToken> ListDeclaratorName(VariableDeclaratorSyntax declarator)
    {
        bool isForLoopVariable = declarator.Parent?.Parent is ForStatementSyntax;
        return isForLoopVariable ? [] : [declarator.Identifier];
    }

    private static IEnumerable<SyntaxToken> ListParameterName(SourceFile file, ParameterSyntax parameter)
    {
        SyntaxNode? owner = parameter.Parent is ParameterListSyntax list ? list.Parent : parameter.Parent;
        if (owner is LambdaExpressionSyntax lambda)
        {
            return IsOneLineExpressionLambda(file, lambda) ? [] : [parameter.Identifier];
        }

        bool isMethodParameter = parameter.Parent is ParameterListSyntax;
        bool isComparerParameter = owner is MethodDeclarationSyntax method && IsComparerContract(method);
        return isMethodParameter && !isComparerParameter ? [parameter.Identifier] : [];
    }

    private static bool IsComparerContract(MethodDeclarationSyntax method)
    {
        if (method.Identifier.Text != CompareMethodName || method.Parent is not TypeDeclarationSyntax type)
        {
            return false;
        }

        IEnumerable<BaseTypeSyntax> baseTypes = type.BaseList?.Types ?? Enumerable.Empty<BaseTypeSyntax>();
        return baseTypes.Any(IsComparerInterface);
    }

    private static bool IsComparerInterface(BaseTypeSyntax baseType)
    {
        TypeSyntax typeName = baseType.Type is QualifiedNameSyntax qualified ? qualified.Right : baseType.Type;
        return typeName is GenericNameSyntax generic && generic.Identifier.Text == ComparerInterfaceName;
    }

    private static bool IsOneLineExpressionLambda(SourceFile file, LambdaExpressionSyntax lambda)
    {
        int startLine = file.GetStartLine(lambda.Span);
        int endLine = file.GetEndLine(lambda.Span);
        return lambda.Block is null && startLine == endLine;
    }
}
