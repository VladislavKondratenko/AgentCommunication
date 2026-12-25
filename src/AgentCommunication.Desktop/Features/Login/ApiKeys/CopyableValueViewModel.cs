using AgentCommunication.Desktop.Features.Shared.Dialogs;
using AgentCommunication.Desktop.Features.Shared.Hosting;

namespace AgentCommunication.Desktop.Features.Login.ApiKeys;

/// <summary>Значення з кнопкою копіювання; IsCopied показує, що воно вже в буфері.</summary>
internal sealed class CopyableValueViewModel : HostScreenViewModel
{
    private readonly IClipboardWriter _clipboard;

    private bool _isCopied;

    public CopyableValueViewModel(string value, IClipboardWriter clipboard, IHostActionRunner runner)
        : base(runner)
    {
        _clipboard = clipboard;
        Value = value;
        CopyCommand = new(CopyAsync);
    }

    public string Value { get; }
    public AsyncCommand CopyCommand { get; }

    public bool IsCopied
    {
        get => _isCopied;
        private set => SetProperty(ref _isCopied, value);
    }

    private async ValueTask CopyAsync(CancellationToken cancellationToken)
    {
        IsCopied = await RunAsync(token => _clipboard.WriteAsync(Value, token), cancellationToken);
    }
}
