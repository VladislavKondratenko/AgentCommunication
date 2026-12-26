using AgentCommunication.Cli.Features.Claims;
using AgentCommunication.Cli.Features.Hooks;
using AgentCommunication.Cli.Features.Images;
using AgentCommunication.Cli.Features.Messages;
using AgentCommunication.Cli.Features.Orchestration;
using AgentCommunication.Cli.Features.Shared;
using AgentCommunication.Cli.Features.Shared.Commands;
using AgentCommunication.Domain;
using AgentCommunication.Protocol.Languages;
using Microsoft.Extensions.DependencyInjection;

namespace AgentCommunication.Cli;

internal static class Registrations
{
    public static IServiceCollection AddCli(this IServiceCollection services)
    {
        services.AddDomain();
        services.AddShared();
        services.AddClaims();
        services.AddMessages();
        services.AddImages();
        services.AddOrchestration();
        services.AddHooks();

        // Lazy: помилка в налаштуваннях каналу має стати кодом виходу всередині CliApplication, а не падінням програми.
        services.AddSingleton(provider => new Lazy<IEnumerable<ICommand>>(provider.GetServices<ICommand>));
        services.AddSingleton(provider => new Lazy<ILanguagePreference>(provider.GetRequiredService<ILanguagePreference>));
        services.AddSingleton<ICliApplication, CliApplication>();

        return services;
    }
}
