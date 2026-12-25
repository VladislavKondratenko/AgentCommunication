using AgentCommunication.Cli.Features.Claims.Close;
using AgentCommunication.Cli.Features.Claims.List;
using AgentCommunication.Cli.Features.Claims.Shared;
using AgentCommunication.Cli.Features.Claims.Submit;
using AgentCommunication.Cli.Features.Shared.Commands;
using Microsoft.Extensions.DependencyInjection;

namespace AgentCommunication.Cli.Features.Claims;

internal static class Registrations
{
    public static IServiceCollection AddClaims(this IServiceCollection services)
    {
        services.AddSingleton<IClaimFormatter, ClaimFormatter>();
        services.AddSingleton<IClaimDetailsValidator, ClaimDetailsValidator>();
        services.AddSingleton<ISubmitResultFormatter, SubmitResultFormatter>();
        services.AddSingleton<ICloseArgumentsValidator, CloseArgumentsValidator>();
        services.AddSingleton<ICommand, ClaimCommand>();
        services.AddSingleton<ICommand, CloseCommand>();
        services.AddSingleton<ICommand, ClaimsCommand>();

        return services;
    }
}
