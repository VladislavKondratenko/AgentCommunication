using AgentCommunication.Cli.Resources;

namespace AgentCommunication.Cli.Features.Shared.ForeignText;

internal sealed class ForeignTextFormatter : IForeignTextFormatter
{
    public const string LinePrefix = "> ";

    private const string ContinuationIndent = "    ";
    private const char LineBreak = '\n';

    private readonly ITextSanitizer _sanitizer;

    public ForeignTextFormatter(ITextSanitizer sanitizer)
    {
        _sanitizer = sanitizer;
    }

    public string FormatBlock(IReadOnlyList<ForeignField> fields)
    {
        IEnumerable<string> lines = fields.SelectMany(FormatField);

        return string.Join(LineBreak, [Texts.ForeignTextStart, .. lines, Texts.ForeignTextEnd]);
    }

    // Кожен рядок має префікс, а продовження — ще й відступ: текст не може видати себе ні за межу, ні за інше поле.
    // Захист тримається на префіксі, а не на словах межі, тож не залежить від мови (X27).
    private IEnumerable<string> FormatField(ForeignField field)
    {
        string text = _sanitizer.RemoveControlCharacters(field.Text);
        string[] lines = text.Split(LineBreak);

        IEnumerable<string> continuation = lines.Skip(1).Select(x => $"{LinePrefix}{ContinuationIndent}{x}");

        return continuation.Prepend($"{LinePrefix}{field.Label}: {lines[0]}");
    }
}
