namespace AgentCommunication.Desktop.Features.Login.Answers;

/// <summary>Тексти кроку з одним полем: номер, код або пароль.</summary>
internal sealed record class AnswerStepText
{
    public required string Title { get; init; }
    public required string Hint { get; init; }
    public required string FieldLabel { get; init; }
    public required string Placeholder { get; init; }
    public required string ActionText { get; init; }
    public required string InvalidText { get; init; }
}
