using Avalonia.Input.Platform;

namespace AgentCommunication.Desktop.Features.Shared.Dialogs;

internal sealed class ClipboardWriter : IClipboardWriter
{
    private readonly IMainWindowProvider _windowProvider;

    public ClipboardWriter(IMainWindowProvider windowProvider)
    {
        _windowProvider = windowProvider;
    }

    public async ValueTask WriteAsync(string text, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        IClipboard clipboard = _windowProvider.GetMainWindow().Clipboard
            ?? throw new InvalidOperationException("Буфер обміну недоступний.");
        await clipboard.SetTextAsync(text);
    }
}
