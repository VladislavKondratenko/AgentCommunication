using System.Globalization;

namespace AgentCommunication.Cli.Tests.Mocks;

/// <summary>Мова текстів на час одного тесту.</summary>
internal sealed class UiLanguage : IDisposable
{
    private readonly CultureInfo _previous = CultureInfo.CurrentUICulture;

    public UiLanguage(string cultureName)
    {
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(cultureName);
    }

    public void Dispose()
    {
        CultureInfo.CurrentUICulture = _previous;
    }
}
