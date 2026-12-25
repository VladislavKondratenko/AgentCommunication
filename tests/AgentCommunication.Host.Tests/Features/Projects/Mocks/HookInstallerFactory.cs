using AgentCommunication.Host.Features.Projects.Hooks;
using AgentCommunication.Host.Features.Projects.Repositories;
using Microsoft.Extensions.Options;

namespace AgentCommunication.Host.Tests.Features.Projects.Mocks;

/// <summary>Установник хуків зі справжніми залежностями: усі вони працюють лише з файлами тесту.</summary>
internal static class HookInstallerFactory
{
    public static HookInstaller CreateInstaller(string programPath)
    {
        HookOptions hookOptions = new() { ProgramPath = programPath };
        IOptions<HookOptions> options = Options.Create(hookOptions);
        HookSettingsFile file = new();
        HookSettingsEditor editor = new(options);

        GitFolderLocator locator = new();
        GitIndexReader indexReader = new();
        GitFolderVerifier verifier = new();
        GitExcludeWriter excludeWriter = new(verifier);
        return new(options, file, editor, locator, indexReader, excludeWriter);
    }
}
