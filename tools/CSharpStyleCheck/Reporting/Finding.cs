namespace CSharpStyleCheck.Reporting;

/// <summary>Одна знахідка: файл, рядок (з 1), правило і повідомлення українською.</summary>
internal sealed record class Finding
{
    public required string Path { get; init; }
    public required int Line { get; init; }
    public required string Rule { get; init; }
    public required string Message { get; init; }
}
