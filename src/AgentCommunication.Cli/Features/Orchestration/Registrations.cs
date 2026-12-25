using AgentCommunication.Cli.Features.Shared.Commands;
using Microsoft.Extensions.DependencyInjection;

namespace AgentCommunication.Cli.Features.Orchestration;

internal static class Registrations
{
    public static IServiceCollection AddOrchestration(this IServiceCollection services)
    {
        services.AddSingleton<ICommand, OrchestratorCommand>();

        return services;
    }
}
