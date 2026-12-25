namespace AgentCommunication.Desktop.Features.Shared.Dialogs;

/// <summary>Системний вибір теки; null — людина передумала.</summary>
internal interface IFolderPicker
{
    public ValueTask<string?> PickAsync(CancellationToken cancellationToken);
}
