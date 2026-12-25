namespace AgentCommunication.Desktop.Features.Shared.Dialogs;

/// <summary>Питає людину; true — вона підтвердила дію.</summary>
internal interface IConfirmationDialog
{
    public ValueTask<bool> ConfirmAsync(ConfirmationRequest request, CancellationToken cancellationToken);
}
