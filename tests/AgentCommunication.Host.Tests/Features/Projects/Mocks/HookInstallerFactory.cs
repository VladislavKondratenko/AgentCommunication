using AgentCommunication.Host.Features.Projects.Hooks;
using AgentCommunication.Host.Features.Projects.Repositories;
using AgentCommunication.Host.Features.Projects.Skills;
using AgentCommunication.Protocol.Skills;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace AgentCommunication.Host.Tests.Features.Projects.Mocks;

/// <summary>Установники хуків і скіла зі справжніми залежностями: усі вони працюють лише з файлами тесту.</summary>
internal static class HookInstallerFactory
{
    /// <summary>Скіл, який збирання поклало поруч із програмами.</summary>
    public static string BuiltSkillPath { get; } = SkillLocation.BuildPath(AppContext.BaseDirectory);

    public static HookInstaller CreateInstaller(string programPath)
    {
        return CreateInstaller(programPath, BuiltSkillPath);
    }

    public static HookInstaller CreateInstaller(string programPath, string skillPath)
    {
        HookOptions hookOptions = new() { ProgramPath = programPath };
        IOptions<HookOptions> options = Options.Create(hookOptions);
        HookSettingsFile file = new();
        HookSettingsEditor editor = new(options);

        UntrackedFileGuard guard = CreateGuard();
        GitExcludeWriter excludeWriter = CreateExcludeWriter();
        SkillInstaller skillInstaller = CreateSkillInstaller(skillPath);
        return new(options, file, editor, guard, excludeWriter, skillInstaller);
    }

    public static SkillInstaller CreateSkillInstaller(string skillPath)
    {
        SkillOptions skillOptions = new() { SourcePath = skillPath };
        IOptions<SkillOptions> options = Options.Create(skillOptions);
        SkillFile file = new();
        UntrackedFileGuard guard = CreateGuard();
        GitExcludeWriter excludeWriter = CreateExcludeWriter();
        return new(options, file, guard, excludeWriter, NullLogger<SkillInstaller>.Instance);
    }

    private static UntrackedFileGuard CreateGuard()
    {
        GitFolderLocator locator = new();
        GitIndexReader indexReader = new();
        return new(locator, indexReader);
    }

    private static GitExcludeWriter CreateExcludeWriter()
    {
        GitFolderVerifier verifier = new();
        return new(verifier);
    }
}
