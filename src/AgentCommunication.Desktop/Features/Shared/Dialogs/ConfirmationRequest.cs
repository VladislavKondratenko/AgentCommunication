namespace AgentCommunication.Desktop.Features.Shared.Dialogs;

/// <summary>Питання перед дією, яку не хочеться зробити випадково.</summary>
internal sealed record class ConfirmationRequest
{
    public required string Title { get; init; }
    public required string Text { get; init; }
    public required string ActionText { get; init; }
}
