using Avalonia.Controls;

namespace AgentCommunication.Desktop.Features.Shared.Dialogs;

internal sealed class LinkOpener : ILinkOpener
{
    private readonly IMainWindowProvider _windowProvider;

    public LinkOpener(IMainWindowProvider windowProvider)
    {
        _windowProvider = windowProvider;
    }

    public async ValueTask<bool> OpenAsync(Uri address, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Window owner = _windowProvider.GetMainWindow();
        return await owner.Launcher.LaunchUriAsync(address);
    }
}
