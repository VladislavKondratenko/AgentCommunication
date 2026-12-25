using AgentCommunication.Cli.Features.Shared.Sessions;
using AgentCommunication.Protocol.Skills;

namespace AgentCommunication.Cli.Features.Hooks.SessionStart;

internal sealed class SkillPathFinder : ISkillPathFinder
{
    private const char ForwardSlash = '/';

    private readonly IProcessEnvironment _environment;

    public SkillPathFinder(IProcessEnvironment environment)
    {
        _environment = environment;
    }

    public string? FindPath()
    {
        string? folder = Path.GetDirectoryName(_environment.ProgramPath);
        string? path = folder is null ? null : SkillLocation.BuildPath(folder);
        // На macOS зворотна риска може бути частиною назви, тож змінюється лише розділювач системи.
        return File.Exists(path) ? path.Replace(Path.DirectorySeparatorChar, ForwardSlash) : null;
    }
}
