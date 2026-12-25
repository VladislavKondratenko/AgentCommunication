using AgentCommunication.Desktop.Features.Shared.Frames;
using Avalonia.Controls;
using Avalonia.Threading;

namespace AgentCommunication.Desktop.Features.Shared.Dialogs;

internal sealed class ConfirmationDialog : IConfirmationDialog
{
    private readonly IMainWindowProvider _windowProvider;
    private readonly IWindowFrame _frame;

    public ConfirmationDialog(IMainWindowProvider windowProvider, IWindowFrame frame)
    {
        _windowProvider = windowProvider;
        _frame = frame;
    }

    public async ValueTask<bool> ConfirmAsync(ConfirmationRequest request, CancellationToken cancellationToken)
    {
        Window owner = _windowProvider.GetMainWindow();
        ConfirmationWindow dialog = new() { DataContext = request };
        _frame.Apply(dialog, dialog.TopBar);

        await using CancellationTokenRegistration registration = cancellationToken.Register(CloseDialog);
        return await dialog.ShowDialog<bool>(owner);

        // Скасувати може будь-який потік, а вікно закриває лише свій.
        void CloseDialog() => Dispatcher.UIThread.Post(dialog.Close);
    }
}
