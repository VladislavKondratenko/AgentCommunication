using AgentCommunication.Desktop.Features.Shared.Hosting;
using AgentCommunication.Desktop.Resources;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AgentCommunication.Desktop.Features.Updates;

/// <summary>Рядок «Оновлення» в налаштуваннях: перевірити зараз, а знайдене — одразу встановити (X66).</summary>
internal sealed class UpdateCheckViewModel : ObservableObject
{
    private readonly UpdateViewModel _update;

    private UpdateCheckState _state;

    public UpdateCheckViewModel(UpdateViewModel update)
    {
        _update = update;
        ActionCommand = new(RunActionAsync);
        // Перевірка за розкладом, поступ завантаження й зміна мови змінюють і цей рядок.
        update.PropertyChanged += (_, _) => OnPropertyChanged(string.Empty);
    }

    public AsyncCommand ActionCommand { get; }
    public bool IsFailed => _update.IsUpdating is false && (_update.IsFailed || _state is UpdateCheckState.Failed);
    public string ActionText => _update.NewVersion is null ? Texts.UpdateCheck : Texts.UpdateNow;

    public string Details => _state switch
    {
        _ when _update.IsUpdating || _update.IsFailed => _update.Details,
        UpdateCheckState.Checking => Texts.UpdateChecking,
        UpdateCheckState.Failed => Texts.UpdateCheckFailed,
        _ when _update.NewVersion is not null => _update.Title,
        UpdateCheckState.Checked => Texts.UpdateLatest,
        _ => Texts.UpdateCheckHint,
    };

    private async ValueTask RunActionAsync(CancellationToken cancellationToken)
    {
        if (_update.NewVersion is not null)
        {
            SetState(UpdateCheckState.None);
            await _update.UpdateCommand.ExecuteAsync(cancellationToken);
            return;
        }

        SetState(UpdateCheckState.Checking);
        bool isChecked = await _update.CheckNowAsync(cancellationToken);
        UpdateCheckState result = isChecked ? UpdateCheckState.Checked : UpdateCheckState.Failed;
        SetState(result);
    }

    private void SetState(UpdateCheckState state)
    {
        _state = state;
        OnPropertyChanged(string.Empty);
    }
}
