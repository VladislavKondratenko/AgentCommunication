using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CSharpStyleCheck.Checks.Functions;

/// <summary>Спільний опис методу, конструктора, локальної функції чи лямбди для перевірок розміру й розмітки.</summary>
internal sealed record class FunctionInfo
{
    public required FunctionKind Kind { get; init; }
    public required SyntaxNode Node { get; init; }
    public required string Name { get; init; }
    public required SyntaxToken Anchor { get; init; }
    public required int SignatureStart { get; init; }
    public ParameterListSyntax? Parameters { get; init; }
    public BlockSyntax? Body { get; init; }
}
