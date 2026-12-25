using AgentCommunication.Host.Features.Connection.Services;
using AgentCommunication.Protocol.Window;
using Microsoft.Extensions.DependencyInjection;

namespace AgentCommunication.Host.Features.Connection;

internal static class Registrations
{
    public static IServiceCollection AddConnection(this IServiceCollection services)
    {
        services.AddSingleton<IWindowHost, WindowHost>();
        services.AddSingleton<IHostControl, HostControl>();
        services.AddHostedService<ConnectionResumeWorker>();
        return services;
    }
}
