using Avalonia.Controls;
using Avalonia.Threading;

namespace AgentCommunication.Desktop.Features.Shared.Dialogs;

internal sealed class ConfirmationDialog : IConfirmationDialog
{
    private readonly IMainWindowProvider _windowProvider;

    public ConfirmationDialog(IMainWindowProvider windowProvider)
    {
        _windowProvider = windowProvider;
    }

    public async ValueTask<bool> ConfirmAsync(ConfirmationRequest request, CancellationToken cancellationToken)
    {
        Window owner = _windowProvider.GetMainWindow();
        ConfirmationWindow dialog = new() { DataContext = request };

        await using CancellationTokenRegistration registration = cancellationToken.Register(CloseDialog);
        return await dialog.ShowDialog<bool>(owner);

        // Скасувати може будь-який потік, а вікно закриває лише свій.
        void CloseDialog() => Dispatcher.UIThread.Post(dialog.Close);
    }
}
