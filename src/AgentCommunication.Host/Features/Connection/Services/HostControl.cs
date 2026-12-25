using AgentCommunication.Protocol.Versions;
using AgentCommunication.Protocol.Window;
using Microsoft.Extensions.Hosting;

namespace AgentCommunication.Host.Features.Connection.Services;

internal sealed class HostControl : IHostControl
{
    private readonly IHostApplicationLifetime _lifetime;
    // Читається на старті: якщо файли замінять під час роботи, пізніше читання дало б уже нову версію.
    private readonly string _startedVersion = ProgramVersion.Current;

    public HostControl(IHostApplicationLifetime lifetime)
    {
        _lifetime = lifetime;
    }

    public ValueTask StopOutdatedAsync(string version, CancellationToken cancellationToken)
    {
        if (version != _startedVersion)
        {
            _lifetime.StopApplication();
        }

        return ValueTask.CompletedTask;
    }
}
