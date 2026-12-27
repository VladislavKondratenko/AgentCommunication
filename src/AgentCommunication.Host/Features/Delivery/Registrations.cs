using AgentCommunication.Host.Features.Claims.Storage;
using AgentCommunication.Host.Features.Delivery.Agents;
using AgentCommunication.Host.Features.Delivery.Handover;
using AgentCommunication.Host.Features.Delivery.Inbox;
using AgentCommunication.Host.Features.Delivery.Questions;
using AgentCommunication.Host.Features.Delivery.Routing;
using AgentCommunication.Host.Features.Delivery.Sync;
using AgentCommunication.Host.Features.Delivery.Unanswered;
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
        services.AddHandover();
        services.AddSingleton<IReachableChats, ReachableChats>();
        services.AddSingleton<ILetterRecipientFinder, LetterRecipientFinder>();
        services.AddSingleton<IOrchestratorLetterFilter, OrchestratorLetterFilter>();
        services.AddSingleton<IOrchestratorAppointer, OrchestratorAppointer>();
        services.AddSingleton<IDeliveryPlanner, DeliveryPlanner>();
        services.AddSingleton<ILetterCleaner, LetterCleaner>();
        services.AddSingleton<IAlbumFinder, AlbumFinder>();
        services.AddSingleton<IChatInbox, ChatInbox>();
        services.AddSingleton<IClaimLetterBuilder, ClaimLetterBuilder>();
        services.AddSingleton<ILetterBuilder, LetterBuilder>();
        services.AddSingleton<IVoiceTranscriber, VoiceTranscriber>();
        services.AddSingleton<IMessageDispatcher, MessageDispatcher>();
        services.AddSync();
        services.AddSingleton<ISessionMessenger, SessionMessenger>();
        services.AddSingleton<ISignalSchedule, SignalSchedule>();
        services.AddSingleton<IChatWaker, ChatWaker>();
        services.AddAgents();
        services.AddQuestions();
        services.AddUnanswered();
        services.AddHostedService<DeliveryWorker>();
        services.AddHostedService<WakeWorker>();

        return services;
    }

    private static void AddHandover(this IServiceCollection services)
    {
        services.AddSingleton<IChatHandoverFile, ChatHandoverFile>();
        services.AddSingleton<IChatHandoverStore, ChatHandoverStore>();
        services.AddSingleton<IChatRestorer, ChatRestorer>();
    }

    private static void AddSync(this IServiceCollection services)
    {
        services.AddSingleton<ISyncSchedule, SyncSchedule>();
        services.AddSingleton<IGroupRoster, GroupRoster>();
        services.AddSingleton<IChangedAttachmentCleaner, ChangedAttachmentCleaner>();
        services.AddSingleton<IGroupSynchronizer, GroupSynchronizer>();
    }

    private static void AddQuestions(this IServiceCollection services)
    {
        services.AddSingleton<IOpenQuestionFinder, OpenQuestionFinder>();
        services.AddSingleton<IReactionReceiver, ReactionReceiver>();
        services.AddSingleton<IQuestionSchedule, QuestionSchedule>();
        services.AddSingleton<IQuestionPoller, QuestionPoller>();
        services.AddHostedService<QuestionWorker>();
    }

    private static void AddUnanswered(this IServiceCollection services)
    {
        services.AddSingleton<ITaskAnswerFinder, TaskAnswerFinder>();
        services.AddSingleton<IUnansweredTaskReader, UnansweredTaskReader>();
        services.AddSingleton<INoticeSchedule, NoticeSchedule>();
        services.AddSingleton<INoticeTextBuilder, NoticeTextBuilder>();
        services.AddSingleton<INoticeSender, NoticeSender>();
        services.AddSingleton<IUnansweredTaskWatcher, UnansweredTaskWatcher>();
        services.AddHostedService<UnansweredTaskWorker>();
    }

    private static void AddAgents(this IServiceCollection services)
    {
        services.AddSingleton<IConnectionWaiter, ConnectionWaiter>();
        services.AddSingleton<IAgentChatFinder, AgentChatFinder>();
        services.AddSingleton<IChatActivity, ChatActivity>();
        services.AddSingleton<IChatPreparer, ChatPreparer>();
        services.AddSingleton<IAgentHost, AgentHost>();
    }
}
