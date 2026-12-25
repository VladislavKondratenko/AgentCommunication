using AgentCommunication.Desktop.Features.Shared.Hosting;

namespace AgentCommunication.Desktop.Features.Shared.Themes;

/// <summary>Вибір теми: діє одразу, без окремої кнопки. Один на всі екрани, тож усюди показує те саме.</summary>
internal sealed class ThemePickerViewModel : HostScreenViewModel
{
    private readonly IThemeSwitcher _switcher;

    private ThemeOption _selectedOption;

    public ThemePickerViewModel(IThemeSwitcher switcher, IHostActionRunner runner)
        : base(runner)
    {
        _switcher = switcher;
        Options =
        [
            new() { Choice = ThemeChoice.System },
            new() { Choice = ThemeChoice.Light },
            new() { Choice = ThemeChoice.Dark },
        ];
        _selectedOption = FindCurrentOption();
        SaveCommand = new(SaveAsync);
    }

    public IReadOnlyList<ThemeOption> Options { get; }
    public AsyncCommand SaveCommand { get; }

    public ThemeOption? SelectedOption
    {
        get => _selectedOption;
        set
        {
            // Список скидає вибір, коли екран перебудовується; тема від цього не змінюється.
            if (value is not null && SetProperty(ref _selectedOption, value))
            {
                SaveCommand.Execute(null);
            }
        }
    }

    private async ValueTask SaveAsync(CancellationToken cancellationToken)
    {
        // Поки зберігався один вибір, людина могла зробити інший.
        ThemeOption savedOption;
        do
        {
            savedOption = _selectedOption;
            await RunAsync(token => _switcher.SelectAsync(savedOption.Choice, token), cancellationToken);
        }
        while (savedOption != _selectedOption);

        SetProperty(ref _selectedOption, FindCurrentOption(), nameof(SelectedOption));
    }

    private ThemeOption FindCurrentOption()
    {
        return Options.FirstOrDefault(option => option.Choice == _switcher.Choice) ?? Options[0];
    }
}
