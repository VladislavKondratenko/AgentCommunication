using AgentCommunication.Host.Features.Claims.Storage;
using AgentCommunication.Host.Features.Delivery.Agents;
using AgentCommunication.Host.Features.Delivery.Inbox;
using AgentCommunication.Host.Features.Delivery.Routing;
using AgentCommunication.Host.Features.Delivery.Sync;
using AgentCommunication.Host.Features.Delivery.Wake;
using AgentCommunication.Protocol.Agents;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace AgentCommunication.Host.Features.Delivery;

internal static class Registrations
{
    public static IServiceCollection AddDelivery(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<IStateStore<DeliveryState>, StateStore<DeliveryState>>();
        services.AddSingleton<IReachableChats, ReachableChats>();
        services.AddSingleton<ILetterRecipientFinder, LetterRecipientFinder>();
        services.AddSingleton<IOrchestratorLetterFilter, OrchestratorLetterFilter>();
        services.AddSingleton<IOrchestratorAppointer, OrchestratorAppointer>();
        services.AddSingleton<IDeliveryPlanner, DeliveryPlanner>();
        services.AddSingleton<ILetterCleaner, LetterCleaner>();
        services.AddSingleton<IChatInbox, ChatInbox>();
        services.AddSingleton<IClaimLetterBuilder, ClaimLetterBuilder>();
        services.AddSingleton<ILetterBuilder, LetterBuilder>();
        services.AddSingleton<IMessageDispatcher, MessageDispatcher>();
        services.AddSingleton<ISyncSchedule, SyncSchedule>();
        services.AddSingleton<IGroupRoster, GroupRoster>();
        services.AddSingleton<IGroupSynchronizer, GroupSynchronizer>();
        services.AddSingleton<IConnectionWaiter, ConnectionWaiter>();
        services.AddSingleton<IAgentChatFinder, AgentChatFinder>();
        services.AddSingleton<IChatActivity, ChatActivity>();
        services.AddSingleton<IAgentHost, AgentHost>();
        services.AddSingleton<ISessionMessenger, SessionMessenger>();
        services.AddSingleton<ISignalSchedule, SignalSchedule>();
        services.AddSingleton<IChatWaker, ChatWaker>();
        services.AddHostedService<DeliveryWorker>();
        services.AddHostedService<WakeWorker>();

        return services;
    }
}
