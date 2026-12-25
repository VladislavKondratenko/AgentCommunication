using System.Globalization;
using AgentCommunication.Protocol.Languages;
using Avalonia.Threading;

namespace AgentCommunication.Desktop.Features.Shared.Languages;

internal sealed class LanguageSwitcher : ILanguageSwitcher
{
    private readonly ILanguagePreference _preference;

    public LanguageSwitcher(ILanguagePreference preference)
    {
        _preference = preference;
    }

    public event EventHandler? Changed;

    public LanguageChoice Choice => _preference.Choice;

    // Типова культура — для потоків і async-ланцюжків, які ще почнуться; поточна — для того, що вже виконується.
    public void Activate()
    {
        CultureInfo culture = _preference.Culture;
        CultureInfo.DefaultThreadCurrentUICulture = culture;
        CultureInfo.CurrentUICulture = culture;
    }

    public async ValueTask SelectAsync(LanguageChoice choice, CancellationToken cancellationToken)
    {
        await _preference.UpdateAsync(choice, cancellationToken);

        // Окремою дією диспетчера: культура, змінена всередині async-методу, зникає разом із ним,
        // а змінена в дії диспетчера лишається чинною для всього вікна.
        await Dispatcher.UIThread.InvokeAsync(ApplyChoice, DispatcherPriority.Send, cancellationToken);
    }

    private void ApplyChoice()
    {
        Activate();
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
