using AgentCommunication.Desktop.Features.Shared.Hosting;
using AgentCommunication.Protocol.Window;

namespace AgentCommunication.Desktop.Features.Updates;

internal sealed class HostVersionKeeper : IHostVersionKeeper
{
    private readonly IHostControl _host;
    private readonly IHostActionRunner _runner;

    public HostVersionKeeper(IHostControl host, IHostActionRunner runner)
    {
        _host = host;
        _runner = runner;
    }

    public async ValueTask StopOutdatedAsync(string version, CancellationToken cancellationToken)
    {
        // Помилку не показуємо: процес, що завершується, часто не встигає відповісти, а старі версії цієї дії не знають.
        await _runner.RunAsync(token => _host.StopOutdatedAsync(version, token), cancellationToken);
    }
}
