using AgentCommunication.Host.Features.Projects.Hooks;
using AgentCommunication.Host.Tests.Features.Projects.Mocks;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Projects.Skills;

public sealed class SkillInstallationTests : IDisposable
{
    private const string ExcludeLine = "/.claude/skills/agentcomm/SKILL.md";
    private const string HumanLine = "my own rule\n";

    private readonly SkillSandbox _sandbox = new();

    private HookInstaller Installer => _sandbox.Installer;

    [Fact(DisplayName = "Скіл, покладений збиранням поруч із програмами, стає в репозиторій і в список ігнорування")]
    public async Task Install_WhenSkillIsBuilt()
    {
        string source = await File.ReadAllTextAsync(HookInstallerFactory.BuiltSkillPath);
        string expectedStart = source.ReplaceLineEndings("\n");
        using HookInstaller installer = HookInstallerFactory.CreateInstaller(_sandbox.ProgramPath);

        await installer.AddHooksAsync(_sandbox.Root, CancellationToken.None);

        string installed = await File.ReadAllTextAsync(_sandbox.SkillPath);
        string[] excludeLines = await File.ReadAllLinesAsync(_sandbox.BuildPath(".git/info/exclude"));
        string[] files = Directory.GetFiles(_sandbox.BuildPath(".claude/skills/agentcomm"));
        Assert.Contains("name: agentcomm", source, StringComparison.Ordinal);
        Assert.StartsWith(expectedStart, installed, StringComparison.Ordinal);
        Assert.Contains(ExcludeLine, excludeLines);
        Assert.Single(files);
    }

    [Fact(DisplayName = "Прибирання хуків забирає скіл і його теку, а .claude/skills лишає")]
    public async Task Remove_WhenSkillIsInstalled()
    {
        await AddHooksAsync();

        await RemoveHooksAsync();

        string skillFolder = _sandbox.BuildPath(".claude/skills/agentcomm");
        string skillsFolder = _sandbox.BuildPath(".claude/skills");
        Assert.False(Directory.Exists(skillFolder));
        Assert.True(Directory.Exists(skillsFolder));
    }

    [Fact(DisplayName = "Чужий файл у теці скіла лишається")]
    public async Task Remove_WhenFolderHasForeignFile()
    {
        await AddHooksAsync();
        string foreignPath = _sandbox.WriteFile(".claude/skills/agentcomm/notes.md", HumanLine);

        await RemoveHooksAsync();

        Assert.False(File.Exists(_sandbox.SkillPath));
        Assert.True(File.Exists(foreignPath));
    }

    [Fact(DisplayName = "Хуки прибрано вручну — вимкнення однаково забирає скіл")]
    public async Task Remove_WhenHooksAreAlreadyGone()
    {
        await AddHooksAsync();
        File.Delete(_sandbox.BuildPath(SkillSandbox.SettingsFile));

        await RemoveHooksAsync();

        Assert.False(File.Exists(_sandbox.SkillPath));
    }

    [Fact(DisplayName = "Чужий скіл не заважає вимкнути хуки й лишається цілим")]
    public async Task Remove_WhenSkillIsForeign()
    {
        await AddHooksAsync();
        _sandbox.WriteFile(SkillSandbox.SkillFile, HumanLine);

        await RemoveHooksAsync();

        string content = await File.ReadAllTextAsync(_sandbox.SkillPath);
        bool areInstalled = await Installer.HasHooksAsync(_sandbox.Root, CancellationToken.None);
        Assert.Equal(HumanLine, content);
        Assert.False(areInstalled);
    }

    [Theory(DisplayName = "Хуки ввімкнено: застарілий або відсутній скіл оновлюється")]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Update_WhenSkillIsOutdated(bool isPresent)
    {
        await AddHooksAsync();
        if (isPresent is false)
        {
            File.Delete(_sandbox.SkillPath);
        }

        _sandbox.SetSource(SkillSandbox.NewSource);
        await UpdateSkillAsync();

        string content = await File.ReadAllTextAsync(_sandbox.SkillPath);
        Assert.StartsWith(SkillSandbox.NewSource, content, StringComparison.Ordinal);
    }

    [Theory(DisplayName = "Файл, який правила людина, не замінюється й не видаляється")]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Update_WhenHumanEditedSkill(bool isAppended)
    {
        await AddHooksAsync();
        string installed = await File.ReadAllTextAsync(_sandbox.SkillPath);
        string edited = isAppended ? $"{installed}{HumanLine}" : installed.Replace("old", "better");
        await File.WriteAllTextAsync(_sandbox.SkillPath, edited);
        _sandbox.SetSource(SkillSandbox.NewSource);

        await UpdateSkillAsync();
        await AddHooksAsync();
        await RemoveHooksAsync();

        string content = await File.ReadAllTextAsync(_sandbox.SkillPath);
        Assert.Equal(edited, content);
    }

    [Fact(DisplayName = "Зміна самих лише кінців рядків — не правка людини: скіл оновлюється")]
    public async Task Update_WhenLineEndsChanged()
    {
        await AddHooksAsync();
        string installed = await File.ReadAllTextAsync(_sandbox.SkillPath);
        await File.WriteAllTextAsync(_sandbox.SkillPath, installed.ReplaceLineEndings("\r\n"));
        _sandbox.SetSource(SkillSandbox.NewSource);

        await UpdateSkillAsync();

        string content = await File.ReadAllTextAsync(_sandbox.SkillPath);
        Assert.StartsWith(SkillSandbox.NewSource, content, StringComparison.Ordinal);
    }

    [Fact(DisplayName = "Хуки вимкнено — оновлення скіла не ставить")]
    public async Task Update_WhenHooksAreOff()
    {
        await UpdateSkillAsync();

        string claudeFolder = _sandbox.BuildPath(".claude");
        Assert.False(Directory.Exists(claudeFolder));
    }

    [Fact(DisplayName = "Проєкт — worktree: скіл лежить у ньому, а ігнорування — у спільній теці git")]
    public async Task Install_WhenProjectIsWorktree()
    {
        string root = _sandbox.Folder.CreateFolder("feature");
        string gitEntry = _sandbox.Folder.WriteFile("feature/.git", "gitdir: ../repo/.git/worktrees/feature");
        _sandbox.WriteFile(".git/worktrees/feature/gitdir", $"{gitEntry}\n");
        _sandbox.WriteFile(".git/worktrees/feature/commondir", "../..\n");

        await Installer.AddHooksAsync(root, CancellationToken.None);

        string[] excludeLines = await File.ReadAllLinesAsync(_sandbox.BuildPath(".git/info/exclude"));
        bool isInWorktree = File.Exists(Path.Combine(root, SkillSandbox.SkillFile));
        Assert.True(isInWorktree);
        Assert.Contains(ExcludeLine, excludeLines);
        Assert.False(File.Exists(_sandbox.SkillPath));
    }

    public void Dispose()
    {
        _sandbox.Dispose();
    }

    private async Task AddHooksAsync()
    {
        await Installer.AddHooksAsync(_sandbox.Root, CancellationToken.None);
    }

    private async Task RemoveHooksAsync()
    {
        await Installer.RemoveHooksAsync(_sandbox.Root, CancellationToken.None);
    }

    private async Task UpdateSkillAsync()
    {
        await Installer.UpdateSkillAsync(_sandbox.Root, CancellationToken.None);
    }
}
