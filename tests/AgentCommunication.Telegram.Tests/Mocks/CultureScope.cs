using System.Globalization;

namespace AgentCommunication.Telegram.Tests.Mocks;

internal sealed class CultureScope : IDisposable
{
    private readonly CultureInfo _previous = CultureInfo.CurrentUICulture;

    public CultureScope(string cultureName)
    {
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(cultureName);
    }

    public void Dispose()
    {
        CultureInfo.CurrentUICulture = _previous;
    }
}
