using AgentCommunication.Cli.Features.Shared.Arguments;
using AgentCommunication.Cli.Features.Shared.Claims;
using AgentCommunication.Cli.Features.Shared.Errors;
using AgentCommunication.Cli.Features.Shared.ForeignText;
using AgentCommunication.Cli.Features.Shared.Guidance;
using AgentCommunication.Cli.Features.Shared.Inbox;
using AgentCommunication.Cli.Features.Shared.Sessions;
using Microsoft.Extensions.DependencyInjection;

namespace AgentCommunication.Cli.Features.Shared;

internal static class Registrations
{
    public static IServiceCollection AddShared(this IServiceCollection services)
    {
        services.AddSingleton<IArgumentParser, ArgumentParser>();
        services.AddSingleton<IMessageIdParser, MessageIdParser>();
        services.AddSingleton<IProcessEnvironment, ProcessEnvironment>();
        services.AddSingleton<ISessionIdValidator, SessionIdValidator>();
        services.AddSingleton<ISessionLinkProvider, SessionLinkProvider>();
        services.AddSingleton<IAgentSessionProvider, AgentSessionProvider>();
        services.AddSingleton<ITextSanitizer, TextSanitizer>();
        services.AddSingleton<IForeignTextFormatter, ForeignTextFormatter>();
        services.AddSingleton<IClaimFormatter, ClaimFormatter>();
        services.AddSingleton<IErrorDescriber, ErrorDescriber>();
        services.AddSingleton<IProgramCallBuilder, ProgramCallBuilder>();
        services.AddSingleton<ICommandGuide, CommandGuide>();
        services.AddSingleton<IAttachmentFormatter, AttachmentFormatter>();
        services.AddSingleton<IInboxFormatter, InboxFormatter>();

        return services;
    }
}
