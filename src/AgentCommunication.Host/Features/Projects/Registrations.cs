using AgentCommunication.Host.Features.Projects.Hooks;
using AgentCommunication.Host.Features.Projects.Quota;
using AgentCommunication.Host.Features.Projects.Repositories;
using AgentCommunication.Host.Features.Projects.Services;
using AgentCommunication.Host.Features.Projects.Skills;
using AgentCommunication.Host.Features.Projects.Storage;
using AgentCommunication.Host.Features.Projects.Validators;
using AgentCommunication.Telegram;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace AgentCommunication.Host.Features.Projects;

internal static class Registrations
{
    public static IServiceCollection AddProjects(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);

        services.AddSingleton<IProjectStore, ProjectStore>();
        services.AddSingleton<IOriginParser, OriginParser>();
        services.AddSingleton<IGitFolderLocator, GitFolderLocator>();
        services.AddSingleton<IGitIndexReader, GitIndexReader>();
        services.AddSingleton<IGitFolderVerifier, GitFolderVerifier>();
        services.AddSingleton<IGitExcludeWriter, GitExcludeWriter>();
        services.AddSingleton<IUntrackedFileGuard, UntrackedFileGuard>();
        services.AddSingleton<IRepositoryReader, RepositoryReader>();
        services.AddSingleton<IDailyUsageReader, DailyUsageReader>();
        services.AddSingleton<IProjectChangeValidator, ProjectChangeValidator>();
        services.AddSingleton<ISupergroupReader, SupergroupReader>();
        services.AddSingleton<IHookSettingsFile, HookSettingsFile>();
        services.AddSingleton<IHookSettingsEditor, HookSettingsEditor>();
        services.AddSingleton<ISkillFile, SkillFile>();
        services.AddSingleton<ISkillInstaller, SkillInstaller>();
        services.AddSingleton<IHookInstaller, HookInstaller>();
        services.AddSingleton<IHookSwitcher, HookSwitcher>();
        services.AddSingleton<IProjectListEditor, ProjectListEditor>();
        services.AddSingleton<IProjectRegistry, ProjectRegistry>();
        services.AddSingleton<IProjectEditor, ProjectEditor>();
        services.AddSingleton<IGroupWhitelist, GroupWhitelist>();
        services.AddSingleton<ISendQuota, SendQuota>();
        services.AddHostedService<SkillUpdateWorker>();

        return services;
    }
}
