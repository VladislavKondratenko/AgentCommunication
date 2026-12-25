namespace AgentCommunication.Desktop.Features.Shared.Dialogs;

/// <summary>Відкриває адресу в браузері; false — система цього не зробила.</summary>
internal interface ILinkOpener
{
    public ValueTask<bool> OpenAsync(Uri address, CancellationToken cancellationToken);
}
