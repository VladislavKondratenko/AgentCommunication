using AgentCommunication.Domain.Errors;
using AgentCommunication.Host.Features.Projects.Skills;
using AgentCommunication.Host.Tests.Features.Projects.Mocks;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Projects.Skills;

public sealed class SkillRefusalTests : IDisposable
{
    private const string ForeignSkill = "---\nname: agentcomm\n---\nteam rules\n";

    private readonly SkillSandbox _sandbox = new();

    [Fact(DisplayName = "Чужий скіл на цьому місці — відмова, ні хуків, ні змін")]
    public async Task Install_WhenSkillIsForeign()
    {
        _sandbox.WriteFile(SkillSandbox.SkillFile, ForeignSkill);

        await AssertRefusedAsync();

        string content = await File.ReadAllTextAsync(_sandbox.SkillPath);
        Assert.Equal(ForeignSkill, content);
    }

    [Fact(DisplayName = "Скіл відстежує git — відмова, ні хуків, ні змін")]
    public async Task Install_WhenSkillIsTracked()
    {
        byte[] index = Convert.FromBase64String(GitIndexExample.SkillVersion);
        await File.WriteAllBytesAsync(_sandbox.BuildPath(".git/index"), index);

        await AssertRefusedAsync();

        Assert.False(File.Exists(_sandbox.SkillPath));
    }

    [Theory(DisplayName = "Тека на шляху веде назовні — відмова, назовні нічого не з'являється")]
    [InlineData(".claude/skills")]
    [InlineData(".claude/skills/agentcomm")]
    public async Task Install_WhenFolderIsLinked(string linkedFolder)
    {
        string outside = _sandbox.Folder.CreateFolder("outside");
        string link = _sandbox.BuildPath(linkedFolder);
        string parent = Path.GetDirectoryName(link) ?? link;
        Directory.CreateDirectory(parent);
        await FolderLink.CreateAsync(link, outside);

        try
        {
            await AssertRefusedAsync();
            Assert.Empty(Directory.GetFileSystemEntries(outside));
        }
        finally
        {
            // Рекурсивне прибирання тимчасової теки не вміє видаляти junction.
            Directory.Delete(link);
        }
    }

    [Fact(DisplayName = "Налаштування не записалися — щойно поставлений скіл прибрано")]
    public async Task Install_WhenSettingsFail()
    {
        _sandbox.AddSettingsObstacle();

        await Assert.ThrowsAnyAsync<Exception>(
            async () => await _sandbox.Installer.AddHooksAsync(_sandbox.Root, CancellationToken.None));

        Assert.False(File.Exists(_sandbox.SkillPath));
    }

    [Fact(DisplayName = "Хуки не прибралися — скіл повертається з тим самим текстом")]
    public async Task Remove_WhenSettingsFail()
    {
        await _sandbox.Installer.AddHooksAsync(_sandbox.Root, CancellationToken.None);
        string expected = await File.ReadAllTextAsync(_sandbox.SkillPath);
        _sandbox.AddSettingsObstacle();

        await Assert.ThrowsAnyAsync<Exception>(
            async () => await _sandbox.Installer.RemoveHooksAsync(_sandbox.Root, CancellationToken.None));

        string content = await File.ReadAllTextAsync(_sandbox.SkillPath);
        bool areInstalled = await _sandbox.Installer.HasHooksAsync(_sandbox.Root, CancellationToken.None);
        Assert.Equal(expected, content);
        Assert.True(areInstalled);
    }

    [Fact(DisplayName = "Людина зберегла файл між перевіркою й записом — відмова, її текст цілий")]
    public async Task Apply_WhenFileChangesMeanwhile()
    {
        string sourcePath = _sandbox.Folder.WriteFile("source.md", SkillSandbox.NewSource);
        SkillInstaller installer = HookInstallerFactory.CreateSkillInstaller(sourcePath);
        SkillChange? change = await installer.FindInstallChangeAsync(_sandbox.Root, CancellationToken.None);
        _sandbox.WriteFile(SkillSandbox.SkillFile, ForeignSkill);

        await Assert.ThrowsAsync<DomainException>(
            async () => await installer.ApplyAsync(change, _ => ValueTask.CompletedTask, CancellationToken.None));

        string content = await File.ReadAllTextAsync(_sandbox.SkillPath);
        Assert.Equal(ForeignSkill, content);
    }

    public void Dispose()
    {
        _sandbox.Dispose();
    }

    private async Task AssertRefusedAsync()
    {
        DomainException exception = await Assert.ThrowsAsync<DomainException>(
            async () => await _sandbox.Installer.AddHooksAsync(_sandbox.Root, CancellationToken.None));

        string settingsPath = _sandbox.BuildPath(SkillSandbox.SettingsFile);
        string excludePath = _sandbox.BuildPath(".git/info/exclude");
        Assert.Equal(ErrorCode.InvalidInput, exception.Code);
        Assert.Contains(SkillSandbox.SkillFile, exception.Message, StringComparison.Ordinal);
        Assert.False(File.Exists(settingsPath));
        Assert.False(File.Exists(excludePath));
    }
}
