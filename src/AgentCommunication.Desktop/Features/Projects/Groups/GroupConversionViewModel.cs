using AgentCommunication.Desktop.Features.Shared.Dialogs;
using AgentCommunication.Desktop.Features.Shared.Hosting;
using AgentCommunication.Desktop.Resources;
using AgentCommunication.Domain.Connection;
using AgentCommunication.Protocol.Window;

namespace AgentCommunication.Desktop.Features.Projects.Groups;

/// <summary>Перетворення вибраної звичайної групи на супергрупу: лише після згоди людини (X34).</summary>
internal sealed class GroupConversionViewModel : HostScreenViewModel
{
    private readonly IWindowHost _host;
    private readonly IConfirmationDialog _confirmationDialog;
    private readonly Func<ConvertedGroup, CancellationToken, ValueTask> _acceptConverted;

    private GroupSummary? _target;
    private bool _isRunning;

    public GroupConversionViewModel(
        IWindowHost host,
        IHostActionRunner runner,
        IConfirmationDialog confirmationDialog,
        Func<ConvertedGroup, CancellationToken, ValueTask> acceptConverted)
        : base(runner)
    {
        _host = host;
        _confirmationDialog = confirmationDialog;
        _acceptConverted = acceptConverted;
        ConvertCommand = new(ConfirmConversionAsync);
    }

    public AsyncCommand ConvertCommand { get; }
    public bool IsOffered => _target is not null;
    public string Note => IsRunning ? Texts.GroupConverting : Texts.GroupConversionNote;

    public bool IsRunning
    {
        get => _isRunning;
        private set
        {
            SetProperty(ref _isRunning, value);
            OnPropertyChanged(nameof(Note));
        }
    }

    // Помилка стосується попереднього вибору або списку, тож із новим вона вже зайва.
    public void SetTarget(GroupSummary? group)
    {
        _target = group is { IsSupergroup: false } ? group : null;
        ReportActionError(null);
        OnPropertyChanged(nameof(IsOffered));
    }

    private async ValueTask ConfirmConversionAsync(CancellationToken cancellationToken)
    {
        if (_target is not { } basicGroup)
        {
            return;
        }

        ConfirmationRequest request = new()
        {
            Title = Texts.FormatGroupConversionConfirmTitle(basicGroup.Title),
            Text = Texts.GroupConversionConfirmText,
            ActionText = Texts.GroupConvert,
        };
        bool isConfirmed = await _confirmationDialog.ConfirmAsync(request, cancellationToken);
        if (isConfirmed)
        {
            await ConvertAsync(basicGroup, cancellationToken);
        }
    }

    private async ValueTask ConvertAsync(GroupSummary basicGroup, CancellationToken cancellationToken)
    {
        GroupSummary? supergroup = null;

        IsRunning = true;
        await RunAsync(
            async token => supergroup = await _host.ConvertGroupAsync(basicGroup.Id, token), cancellationToken);
        if (supergroup is not null)
        {
            ConvertedGroup converted = new() { BasicGroup = basicGroup, Supergroup = supergroup };
            await _acceptConverted(converted, cancellationToken);
        }

        IsRunning = false;
    }
}
