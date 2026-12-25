using AgentCommunication.Cli.Features.Messages.Inbox;
using AgentCommunication.Cli.Features.Messages.Reply;
using AgentCommunication.Cli.Features.Messages.Wait;
using AgentCommunication.Cli.Features.Shared.Commands;
using Microsoft.Extensions.DependencyInjection;

namespace AgentCommunication.Cli.Features.Messages;

internal static class Registrations
{
    public static IServiceCollection AddMessages(this IServiceCollection services)
    {
        services.AddSingleton<IReplyTextValidator, ReplyTextValidator>();
        services.AddSingleton<IMessageWaiter, MessageWaiter>();
        services.AddSingleton<ICommand, ReplyCommand>();
        services.AddSingleton<ICommand, InboxCommand>();
        services.AddSingleton<ICommand, WaitCommand>();

        return services;
    }
}
