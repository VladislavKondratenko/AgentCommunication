using AgentCommunication.Desktop.Features.Shared.Hosting;
using AgentCommunication.Protocol.Languages;

namespace AgentCommunication.Desktop.Features.Shared.Languages;

/// <summary>Вибір мови: діє одразу, без окремої кнопки.</summary>
internal sealed class LanguagePickerViewModel : HostScreenViewModel
{
    private readonly ILanguageSwitcher _switcher;

    private LanguageOption _selectedOption;

    public LanguagePickerViewModel(ILanguageSwitcher switcher, IHostActionRunner runner)
        : base(runner)
    {
        _switcher = switcher;
        Options =
        [
            new() { Choice = LanguageChoice.System },
            new() { Choice = LanguageChoice.Ukrainian },
            new() { Choice = LanguageChoice.English },
        ];
        _selectedOption = FindCurrentOption();
        SaveCommand = new(SaveAsync);
    }

    public IReadOnlyList<LanguageOption> Options { get; }
    public AsyncCommand SaveCommand { get; }

    // Після зміни мови вікно будується заново, і фокус клавіатури треба повернути на цей самий вибір.
    public bool IsFocusExpected { get; set; }

    public LanguageOption? SelectedOption
    {
        get => _selectedOption;
        set
        {
            // Список скидає вибір, коли вікно перебудовується; мова від цього не змінюється.
            if (value is not null && SetProperty(ref _selectedOption, value))
            {
                SaveCommand.Execute(null);
            }
        }
    }

    private async ValueTask SaveAsync(CancellationToken cancellationToken)
    {
        LanguageOption savedOption;
        do
        {
            savedOption = _selectedOption;
            IsFocusExpected = true;
            await RunAsync(token => _switcher.SelectAsync(savedOption.Choice, token), cancellationToken);
        }
        while (savedOption != _selectedOption);

        SetProperty(ref _selectedOption, FindCurrentOption(), nameof(SelectedOption));
    }

    private LanguageOption FindCurrentOption()
    {
        return Options.FirstOrDefault(option => option.Choice == _switcher.Choice) ?? Options[0];
    }
}
