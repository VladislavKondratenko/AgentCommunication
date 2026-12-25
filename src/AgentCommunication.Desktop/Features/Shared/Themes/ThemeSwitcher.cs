using Avalonia;
using Avalonia.Styling;
using Avalonia.Threading;

namespace AgentCommunication.Desktop.Features.Shared.Themes;

internal sealed class ThemeSwitcher : IThemeSwitcher
{
    private readonly IThemePreference _preference;

    public ThemeSwitcher(IThemePreference preference)
    {
        _preference = preference;
    }

    public ThemeChoice Choice => _preference.Choice;

    // Тема програми, а не вікна: з неї беруть кольори й діалоги, меню трею та рідна рамка.
    public void Activate()
    {
        if (Application.Current is { } application)
        {
            application.RequestedThemeVariant = FindVariant(Choice);
        }
    }

    public async ValueTask SelectAsync(ThemeChoice choice, CancellationToken cancellationToken)
    {
        await _preference.UpdateAsync(choice, cancellationToken);
        await Dispatcher.UIThread.InvokeAsync(Activate, DispatcherPriority.Send, cancellationToken);
    }

    private static ThemeVariant FindVariant(ThemeChoice choice)
    {
        return choice switch
        {
            ThemeChoice.Light => ThemeVariant.Light,
            ThemeChoice.Dark => ThemeVariant.Dark,
            _ => ThemeVariant.Default,
        };
    }
}
