using AgentCommunication.Desktop.Features.Shared.Hosting;
using AgentCommunication.Protocol.Updates;
using AgentCommunication.Protocol.Window;

namespace AgentCommunication.Desktop.Features.Updates;

internal sealed class HostVersionKeeper : IHostVersionKeeper
{
    private readonly IHostControl _host;
    private readonly IUpdateMark _updateMark;
    private readonly IHostActionRunner _runner;

    public HostVersionKeeper(IHostControl host, IUpdateMark updateMark, IHostActionRunner runner)
    {
        _host = host;
        _updateMark = updateMark;
        _runner = runner;
    }

    public async ValueTask StopForUpdateAsync(string version, CancellationToken cancellationToken)
    {
        // Позначка раніше за зупинку: інакше чат устиг би підняти процес між ними.
        _updateMark.Set();
        await StopAsync(version, cancellationToken);
    }

    public async ValueTask StopOutdatedAsync(string version, CancellationToken cancellationToken)
    {
        await _runner.RunAsync(ClearMark, cancellationToken);
        await StopAsync(version, cancellationToken);
    }

    // Не прибрана позначка сама перестає діяти за хвилину, тож через неї вікно не зупиняється.
    private ValueTask ClearMark(CancellationToken cancellationToken)
    {
        _updateMark.Clear();
        return ValueTask.CompletedTask;
    }

    private async ValueTask StopAsync(string version, CancellationToken cancellationToken)
    {
        // Помилку не показуємо: процес, що завершується, часто не встигає відповісти, а старі версії цієї дії не знають.
        await _runner.RunAsync(token => _host.StopOutdatedAsync(version, token), cancellationToken);
    }
}
