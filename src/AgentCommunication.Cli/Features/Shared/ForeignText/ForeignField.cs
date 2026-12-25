namespace AgentCommunication.Cli.Features.Shared.ForeignText;

/// <summary>Поле чужого тексту: Label — наша назва, Text — недовірені дані з Telegram (A5).</summary>
internal sealed record class ForeignField
{
    public required string Label { get; init; }
    public required string Text { get; init; }
}
