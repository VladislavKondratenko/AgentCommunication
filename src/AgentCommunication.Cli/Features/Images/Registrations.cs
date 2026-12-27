using AgentCommunication.Cli.Features.Images.Download;
using AgentCommunication.Cli.Features.Images.Send;
using AgentCommunication.Cli.Features.Shared.Commands;
using Microsoft.Extensions.DependencyInjection;

namespace AgentCommunication.Cli.Features.Images;

internal static class Registrations
{
    public static IServiceCollection AddImages(this IServiceCollection services)
    {
        services.AddSingleton<ISendImageArgumentsValidator, SendImageArgumentsValidator>();
        services.AddSingleton<ICommand, ImageCommand>();
        services.AddSingleton<ICommand, FileCommand>();
        services.AddSingleton<ICommand, SendImageCommand>();

        return services;
    }
}
