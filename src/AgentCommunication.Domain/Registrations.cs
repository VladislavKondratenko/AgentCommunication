using AgentCommunication.Domain.Claims;
using AgentCommunication.Domain.Messages;
using Microsoft.Extensions.DependencyInjection;

namespace AgentCommunication.Domain;

/// <summary>Реєстрація доменних правил; усі вони без стану.</summary>
public static class Registrations
{
    public static IServiceCollection AddDomain(this IServiceCollection services)
    {
        services.AddSingleton<IClaimMessageFormatter, ClaimMessageFormatter>();
        services.AddSingleton<IClaimMessageParser, ClaimMessageParser>();
        services.AddSingleton<IClaimHistoryReader, ClaimHistoryReader>();
        services.AddSingleton<IClaimOverlapFinder, ClaimOverlapFinder>();
        services.AddSingleton<ITopicReplyCounter, TopicReplyCounter>();
        services.AddSingleton<IMarkupParser, MarkupParser>();
        services.AddSingleton<ITaskMessageParser, TaskMessageParser>();

        return services;
    }
}
