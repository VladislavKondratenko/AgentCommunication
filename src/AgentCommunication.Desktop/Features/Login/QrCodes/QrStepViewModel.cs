using AgentCommunication.Desktop.Features.Shared.Hosting;
using AgentCommunication.Domain.Connection;
using CommunityToolkit.Mvvm.Input;

namespace AgentCommunication.Desktop.Features.Login.QrCodes;

internal sealed class QrStepViewModel : LoginStepViewModel
{
    private readonly IQrMatrixBuilder _matrixBuilder;

    private string? _loginUrl;
    private QrMatrix? _matrix;

    public QrStepViewModel(
        IHostActionRunner runner,
        IQrMatrixBuilder matrixBuilder,
        ILoginEntrySelector entrySelector)
        : base(runner)
    {
        _matrixBuilder = matrixBuilder;
        ReturnCommand = new RelayCommand(() => entrySelector.Select(LoginEntry.ApiKey));
        SelectPhoneCommand = new RelayCommand(() => entrySelector.Select(LoginEntry.Phone));
    }

    public IRelayCommand ReturnCommand { get; }
    public IRelayCommand SelectPhoneCommand { get; }

    public QrMatrix? Matrix
    {
        get => _matrix;
        private set => SetProperty(ref _matrix, value);
    }

    public override void ApplyStatus(ConnectionStatus status)
    {
        base.ApplyStatus(status);
        if (status.QrLoginUrl == _loginUrl)
        {
            return;
        }

        _loginUrl = status.QrLoginUrl;
        Matrix = _loginUrl is null ? null : _matrixBuilder.Build(_loginUrl);
    }
}
