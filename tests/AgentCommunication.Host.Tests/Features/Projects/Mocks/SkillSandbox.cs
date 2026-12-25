using AgentCommunication.Host.Features.Projects.Hooks;

namespace AgentCommunication.Host.Tests.Features.Projects.Mocks;

/// <summary>Репозиторій тесту й установник, якому можна підмінити версію скіла.</summary>
internal sealed class SkillSandbox : IDisposable
{
    public const string SkillFile = ".claude/skills/agentcomm/SKILL.md";
    public const string SettingsFile = ".claude/settings.local.json";
    public const string OldSource = "---\nname: agentcomm\n---\nold rules\n";
    public const string NewSource = "---\nname: agentcomm\n---\nnew rules\n";

    private const string RepositoryFolder = "repo";
    private const string SourceFile = "app/skill/SKILL.md";

    private readonly string _sourcePath;

    public SkillSandbox()
    {
        Root = Folder.CreateFolder(RepositoryFolder);
        Folder.CreateFolder($"{RepositoryFolder}/.git");
        ProgramPath = Folder.WriteFile("app/AgentCommunication.Cli.exe", string.Empty);
        _sourcePath = Folder.WriteFile(SourceFile, OldSource);
        Installer = HookInstallerFactory.CreateInstaller(ProgramPath, _sourcePath);
    }

    public TemporaryFolder Folder { get; } = new();

    public string Root { get; }

    public string ProgramPath { get; }

    public HookInstaller Installer { get; }

    public string SkillPath => BuildPath(SkillFile);

    public void SetSource(string text)
    {
        File.WriteAllText(_sourcePath, text);
    }

    public string BuildPath(string relativePath)
    {
        // cmd.exe, яка створює junction, прийняла б пряму риску за ключ.
        string path = Path.Combine(Root, relativePath);
        return Path.GetFullPath(path);
    }

    public string WriteFile(string relativePath, string content)
    {
        return Folder.WriteFile($"{RepositoryFolder}/{relativePath}", content);
    }

    /// <summary>Тека на місці тимчасового файла: кожен запис налаштувань завершується збоєм.</summary>
    public void AddSettingsObstacle()
    {
        Folder.CreateFolder($"{RepositoryFolder}/{SettingsFile}.agentcomm.tmp");
    }

    public void Dispose()
    {
        Installer.Dispose();
        Folder.Dispose();
    }
}
