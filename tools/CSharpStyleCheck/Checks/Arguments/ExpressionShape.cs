using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CSharpStyleCheck.Checks.Arguments;

/// <summary>Синтаксична класифікація виразів для S22: просте значення, одна дія чи більше.</summary>
internal static class ExpressionShape
{
    private const string NameofKeyword = "nameof";

    public static bool IsAcceptableArgument(ExpressionSyntax expression)
    {
        ExpressionSyntax inner = StripWrappers(expression);
        bool isLambda = inner is LambdaExpressionSyntax or AnonymousMethodExpressionSyntax;
        return isLambda || IsAcceptable(inner);
    }

    public static bool IsAcceptable(ExpressionSyntax expression)
    {
        ExpressionSyntax inner = StripWrappers(expression);
        return IsSimple(inner) || IsSingleAction(inner);
    }

    private static ExpressionSyntax StripWrappers(ExpressionSyntax expression)
    {
        return expression switch
        {
            ParenthesizedExpressionSyntax parenthesized => StripWrappers(parenthesized.Expression),
            PostfixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.SuppressNullableWarningExpression } forgiving => StripWrappers(forgiving.Operand),
            _ => expression,
        };
    }

    private static bool IsSimple(ExpressionSyntax expression)
    {
        ExpressionSyntax inner = StripWrappers(expression);
        return IsLeaf(inner) || inner switch
        {
            MemberAccessExpressionSyntax access => IsSimple(access.Expression),
            ConditionalAccessExpressionSyntax conditional => IsSimple(conditional.Expression) && IsSimple(conditional.WhenNotNull),
            ElementAccessExpressionSyntax element => IsSimple(element.Expression) && HasSimpleIndexes(element.ArgumentList),
            CastExpressionSyntax cast => IsSimple(cast.Expression),
            PrefixUnaryExpressionSyntax prefix => IsSimplePrefix(prefix),
            InvocationExpressionSyntax invocation => IsNameof(invocation),
            CollectionExpressionSyntax collection => collection.Elements.All(IsSimpleElement),
            _ => false,
        };
    }

    private static bool IsLeaf(ExpressionSyntax expression)
    {
        return expression is IdentifierNameSyntax or GenericNameSyntax or LiteralExpressionSyntax
            or ThisExpressionSyntax or BaseExpressionSyntax or DefaultExpressionSyntax or PredefinedTypeSyntax
            or TypeOfExpressionSyntax or SizeOfExpressionSyntax or InterpolatedStringExpressionSyntax
            or DeclarationExpressionSyntax or MemberBindingExpressionSyntax;
    }

    private static bool IsSimplePrefix(PrefixUnaryExpressionSyntax prefix)
    {
        return prefix.Kind() switch
        {
            SyntaxKind.UnaryMinusExpression => prefix.Operand is LiteralExpressionSyntax,
            SyntaxKind.IndexExpression => IsSimple(prefix.Operand),
            _ => false,
        };
    }

    private static bool IsNameof(InvocationExpressionSyntax invocation)
    {
        bool isNameof = invocation.Expression is IdentifierNameSyntax { Identifier.ValueText: NameofKeyword };
        return isNameof && HasSimpleArguments(invocation.ArgumentList);
    }

    private static bool IsSimpleElement(CollectionElementSyntax element)
    {
        return element switch
        {
            ExpressionElementSyntax single => IsSimple(single.Expression),
            SpreadElementSyntax spread => IsSimple(spread.Expression),
            _ => false,
        };
    }

    private static bool IsSingleAction(ExpressionSyntax expression)
    {
        return expression switch
        {
            BinaryExpressionSyntax binary => IsSingleBinary(binary),
            PrefixUnaryExpressionSyntax prefix => IsSimple(prefix.Operand),
            PostfixUnaryExpressionSyntax postfix => IsSimple(postfix.Operand),
            InvocationExpressionSyntax invocation => IsSimple(invocation.Expression) && HasSimpleArguments(invocation.ArgumentList),
            ObjectCreationExpressionSyntax creation => creation.Initializer is null && HasSimpleArguments(creation.ArgumentList),
            ImplicitObjectCreationExpressionSyntax created => created.Initializer is null && HasSimpleArguments(created.ArgumentList),
            ArrayCreationExpressionSyntax array => array.Initializer is null && HasSimpleSizes(array),
            TupleExpressionSyntax tuple => tuple.Arguments.All(argument => IsSimple(argument.Expression)),
            ConditionalAccessExpressionSyntax conditional => IsSimple(conditional.Expression) && IsSingleAction(conditional.WhenNotNull),
            _ => false,
        };
    }

    private static bool IsSingleBinary(BinaryExpressionSyntax binary)
    {
        return binary.Kind() switch
        {
            SyntaxKind.LogicalAndExpression or SyntaxKind.LogicalOrExpression or SyntaxKind.CoalesceExpression => false,
            SyntaxKind.IsExpression or SyntaxKind.AsExpression => IsSimple(binary.Left),
            _ => IsSimple(binary.Left) && IsSimple(binary.Right),
        };
    }

    private static bool HasSimpleArguments(ArgumentListSyntax? list)
    {
        return list is null || list.Arguments.All(argument => IsSimple(argument.Expression));
    }

    private static bool HasSimpleSizes(ArrayCreationExpressionSyntax array)
    {
        return array.Type.RankSpecifiers.SelectMany(rank => rank.Sizes).All(IsSimple);
    }

    private static bool HasSimpleIndexes(BracketedArgumentListSyntax list)
    {
        return list.Arguments.All(argument => IsSimpleIndex(argument.Expression));
    }

    private static bool IsSimpleIndex(ExpressionSyntax expression)
    {
        ExpressionSyntax inner = StripWrappers(expression);
        return inner switch
        {
            BinaryExpressionSyntax binary when IsArithmetic(binary) => IsSimple(binary.Left) && IsSimple(binary.Right),
            RangeExpressionSyntax range => IsOptionalSimpleIndex(range.LeftOperand) && IsOptionalSimpleIndex(range.RightOperand),
            _ => IsSimple(inner),
        };
    }

    private static bool IsOptionalSimpleIndex(ExpressionSyntax? expression)
    {
        return expression is null || IsSimpleIndex(expression);
    }

    private static bool IsArithmetic(BinaryExpressionSyntax binary)
    {
        return binary.Kind() is SyntaxKind.AddExpression or SyntaxKind.SubtractExpression
            or SyntaxKind.MultiplyExpression or SyntaxKind.DivideExpression or SyntaxKind.ModuloExpression;
    }
}
