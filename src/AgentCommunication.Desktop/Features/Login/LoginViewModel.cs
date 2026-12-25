using AgentCommunication.Domain.Connection;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AgentCommunication.Desktop.Features.Login;

/// <summary>Майстер підключення: крок визначає стан з'єднання або екран, який людина відкрила сама.</summary>
internal sealed class LoginViewModel : ObservableObject
{
    private readonly ILoginStepFactory _stepFactory;
    private readonly ILoginEntrySelector _entrySelector;

    private LoginStepKind _stepKind = LoginStepKind.Connecting;
    private LoginStepViewModel _step;

    public LoginViewModel(ILoginStepFactory stepFactory, ILoginEntrySelector entrySelector)
    {
        _stepFactory = stepFactory;
        _entrySelector = entrySelector;
        _step = stepFactory.CreateStep(_stepKind);
    }

    public LoginStepViewModel Step
    {
        get => _step;
        private set => SetProperty(ref _step, value);
    }

    public void Apply(ConnectionStatus status)
    {
        LoginStepKind stepKind = FindStepKind(status.State);
        if (stepKind != _stepKind)
        {
            _stepKind = stepKind;
            Step = _stepFactory.CreateStep(stepKind);
        }

        Step.ApplyStatus(status);
    }

    // Введене не має переживати вихід із майстра: наступний вхід починається з порожніх полів.
    public void Reset()
    {
        ConnectionStatus unknown = new() { State = ConnectionState.Unknown };
        Apply(unknown);
    }

    private LoginStepKind FindStepKind(ConnectionState state)
    {
        return (_entrySelector.Entry, state) switch
        {
            (LoginEntry.ApiKey, _) => LoginStepKind.ApiKey,
            (LoginEntry.Phone, ConnectionState.WaitingForQrScan) => LoginStepKind.Phone,
            (_, ConnectionState.NoKey) => LoginStepKind.ApiKey,
            (_, ConnectionState.WaitingForQrScan) => LoginStepKind.QrCode,
            (_, ConnectionState.WaitingForPhone) => LoginStepKind.Phone,
            (_, ConnectionState.WaitingForCode) => LoginStepKind.Code,
            (_, ConnectionState.WaitingForPassword) => LoginStepKind.Password,
            (_, ConnectionState.Failed) => LoginStepKind.Failed,
            _ => LoginStepKind.Connecting,
        };
    }
}
