using AgentCommunication.Host.Features.Claims.Close;
using AgentCommunication.Host.Features.Claims.Dialog;
using AgentCommunication.Host.Features.Claims.History;
using AgentCommunication.Host.Features.Claims.Reply;
using AgentCommunication.Host.Features.Claims.Sending;
using AgentCommunication.Host.Features.Claims.Storage;
using AgentCommunication.Host.Features.Claims.Submit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace AgentCommunication.Host.Features.Claims;

internal static class Registrations
{
    public static IServiceCollection AddClaims(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<IStateStore<SentMessagesState>, StateStore<SentMessagesState>>();
        services.AddSingleton<IGroupHistory, GroupHistory>();
        services.AddSingleton<IClaimCatalog, ClaimCatalog>();
        services.AddSingleton<ISentMessageLog, SentMessageLog>();
        services.AddSingleton<IDialogLimiter, DialogLimiter>();
        services.AddSingleton<IAgentTextBuilder, AgentTextBuilder>();
        services.AddSingleton<IAgentMessenger, AgentMessenger>();
        services.AddSingleton<IOverlapReader, OverlapReader>();
        services.AddSingleton<IClaimSubmitter, ClaimSubmitter>();
        services.AddSingleton<IClaimCloser, ClaimCloser>();
        services.AddSingleton<IReplySender, ReplySender>();

        return services;
    }
}
