using AgentCommunication.Cli.Features.Hooks.Contract;
using AgentCommunication.Cli.Features.Hooks.PostEdit;
using AgentCommunication.Cli.Features.Hooks.Prompt;
using AgentCommunication.Cli.Features.Hooks.SessionStart;
using AgentCommunication.Cli.Features.Shared.Commands;
using Microsoft.Extensions.DependencyInjection;

namespace AgentCommunication.Cli.Features.Hooks;

internal static class Registrations
{
    public static IServiceCollection AddHooks(this IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IStandardInput, StandardInput>();
        services.AddSingleton<IHookJson, HookJson>();
        services.AddSingleton<ISkillPathFinder, SkillPathFinder>();
        services.AddSingleton<ISessionGuideBuilder, SessionGuideBuilder>();
        services.AddSingleton<IForeignClaimsReader, ForeignClaimsReader>();
        services.AddSingleton<IClaimReminderBuilder, ClaimReminderBuilder>();
        services.AddSingleton<IFailureWarningBuilder, FailureWarningBuilder>();
        services.AddSingleton<IHook, SessionStartHook>();
        services.AddSingleton<IHook, PromptHook>();
        services.AddSingleton<IHook, PostEditHook>();
        services.AddSingleton<ICommand, HookCommand>();

        return services;
    }
}
