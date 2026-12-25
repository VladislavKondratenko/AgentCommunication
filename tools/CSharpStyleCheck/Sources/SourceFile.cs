using CSharpStyleCheck.Reporting;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace CSharpStyleCheck.Sources;

/// <summary>Розібраний файл: дерево, шлях для виводу і зручні операції з рядками.</summary>
internal sealed class SourceFile
{
    private readonly SyntaxTree _tree;
    private readonly SourceText _text;

    public SourceFile(string displayPath, SyntaxTree tree)
    {
        DisplayPath = displayPath;
        _tree = tree;
        _text = tree.GetText();
        Root = tree.GetRoot();
    }

    public string DisplayPath { get; }

    public SyntaxNode Root { get; }

    public int GetStartLine(TextSpan span)
    {
        return _tree.GetLineSpan(span).StartLinePosition.Line + 1;
    }

    public int GetEndLine(TextSpan span)
    {
        return _tree.GetLineSpan(span).EndLinePosition.Line + 1;
    }

    public bool IsBlankLine(int line)
    {
        string text = _text.Lines[line - 1].ToString();
        return string.IsNullOrWhiteSpace(text);
    }

    public Finding CreateFinding(SyntaxNodeOrToken position, string rule, string message)
    {
        int line = GetStartLine(position.Span);
        return new Finding { Path = DisplayPath, Line = line, Rule = rule, Message = message };
    }
}
