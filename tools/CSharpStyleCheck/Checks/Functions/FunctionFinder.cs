using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CSharpStyleCheck.Checks.Functions;

/// <summary>Знаходить у дереві всі одиниці коду з тілом; оператори свідомо пропущено.</summary>
internal static class FunctionFinder
{
    private const string LambdaName = "лямбда";

    public static IEnumerable<FunctionInfo> Find(SyntaxNode root, params FunctionKind[] kinds)
    {
        foreach (SyntaxNode node in root.DescendantNodes())
        {
            FunctionInfo? info = Describe(node);
            if (info is not null && kinds.Contains(info.Kind))
            {
                yield return info;
            }
        }
    }

    private static FunctionInfo? Describe(SyntaxNode node) => node switch
    {
        MethodDeclarationSyntax method => DescribeMethod(method),
        ConstructorDeclarationSyntax constructor => DescribeConstructor(constructor),
        LocalFunctionStatementSyntax local => DescribeLocalFunction(local),
        AccessorDeclarationSyntax accessor => DescribeAccessor(accessor),
        LambdaExpressionSyntax lambda => DescribeLambda(lambda),
        _ => null,
    };

    private static FunctionInfo DescribeMethod(MethodDeclarationSyntax method)
    {
        return new FunctionInfo
        {
            Kind = FunctionKind.Method,
            Node = method,
            Name = method.Identifier.Text,
            Anchor = method.Identifier,
            SignatureStart = FindSignatureStart(method),
            Parameters = method.ParameterList,
            Body = method.Body,
        };
    }

    private static FunctionInfo DescribeConstructor(ConstructorDeclarationSyntax constructor)
    {
        return new FunctionInfo
        {
            Kind = FunctionKind.Constructor,
            Node = constructor,
            Name = constructor.Identifier.Text,
            Anchor = constructor.Identifier,
            SignatureStart = FindSignatureStart(constructor),
            Parameters = constructor.ParameterList,
            Body = constructor.Body,
        };
    }

    private static FunctionInfo DescribeLocalFunction(LocalFunctionStatementSyntax local)
    {
        return new FunctionInfo
        {
            Kind = FunctionKind.LocalFunction,
            Node = local,
            Name = local.Identifier.Text,
            Anchor = local.Identifier,
            SignatureStart = FindSignatureStart(local),
            Parameters = local.ParameterList,
            Body = local.Body,
        };
    }

    private static FunctionInfo DescribeAccessor(AccessorDeclarationSyntax accessor)
    {
        return new FunctionInfo
        {
            Kind = FunctionKind.Accessor,
            Node = accessor,
            Name = accessor.Keyword.Text,
            Anchor = accessor.Keyword,
            SignatureStart = FindSignatureStart(accessor),
            Body = accessor.Body,
        };
    }

    private static FunctionInfo DescribeLambda(LambdaExpressionSyntax lambda)
    {
        return new FunctionInfo
        {
            Kind = FunctionKind.Lambda,
            Node = lambda,
            Name = LambdaName,
            Anchor = lambda.ArrowToken,
            SignatureStart = lambda.SpanStart,
            Body = lambda.Block,
        };
    }

    private static int FindSignatureStart(SyntaxNode node)
    {
        foreach (SyntaxNodeOrToken child in node.ChildNodesAndTokens())
        {
            if (child.IsKind(SyntaxKind.AttributeList) is false)
            {
                return child.SpanStart;
            }
        }

        return node.SpanStart;
    }
}
