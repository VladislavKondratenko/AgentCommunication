using AgentCommunication.Cli.Features.Messages.Inbox;
using AgentCommunication.Cli.Features.Messages.Reply;
using AgentCommunication.Cli.Features.Shared.Commands;
using Microsoft.Extensions.DependencyInjection;

namespace AgentCommunication.Cli.Features.Messages;

internal static class Registrations
{
    public static IServiceCollection AddMessages(this IServiceCollection services)
    {
        services.AddSingleton<IReplyArgumentsValidator, ReplyArgumentsValidator>();
        services.AddSingleton<ICommand, ReplyCommand>();
        services.AddSingleton<ICommand, InboxCommand>();

        return services;
    }
}
