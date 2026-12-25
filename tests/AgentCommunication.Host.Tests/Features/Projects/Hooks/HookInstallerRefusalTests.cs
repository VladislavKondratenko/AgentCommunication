using AgentCommunication.Domain.Errors;
using AgentCommunication.Host.Features.Projects.Hooks;
using AgentCommunication.Host.Tests.Features.Projects.Mocks;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Projects.Hooks;

public sealed class HookInstallerRefusalTests : IDisposable
{
    private const string SettingsFile = "repo/.claude/settings.local.json";

    private readonly TemporaryFolder _folder = new();
    private readonly string _root;
    private readonly string _settingsPath;

    public HookInstallerRefusalTests()
    {
        _root = _folder.CreateFolder("repo");
        _folder.CreateFolder("repo/.git");
        _settingsPath = Path.Combine(_folder.Path, SettingsFile);
    }

    [Theory(DisplayName = "Пошкоджений файл не переписується")]
    [InlineData("{ broken")]
    [InlineData("""{ "hooks": [] }""")]
    [InlineData("""{ "hooks": { "Stop": {} } }""")]
    [InlineData("""{ "model": "a", "model": "b" }""")]
    public async Task Install_WhenFileIsBroken(string content)
    {
        _folder.WriteFile(SettingsFile, content);
        string program = CreateProgram("tools");
        HookInstaller installer = HookInstallerFactory.CreateInstaller(program);

        DomainException exception = await AssertRefusedAsync(installer);

        string contentAfter = await File.ReadAllTextAsync(_settingsPath);
        Assert.Contains("settings.local.json", exception.Message, StringComparison.Ordinal);
        Assert.Equal(content, contentAfter);
    }

    [Fact(DisplayName = "Файл, який відстежує git, не змінюється")]
    public async Task Install_WhenFileIsTracked()
    {
        const string content = "{}";
        byte[] index = Convert.FromBase64String(GitIndexExample.PaddedVersion);
        string indexPath = Path.Combine(_root, ".git", "index");
        await File.WriteAllBytesAsync(indexPath, index);
        _folder.WriteFile(SettingsFile, content);
        string program = CreateProgram("tools");
        HookInstaller installer = HookInstallerFactory.CreateInstaller(program);

        await AssertRefusedAsync(installer);

        string contentAfter = await File.ReadAllTextAsync(_settingsPath);
        Assert.Equal(content, contentAfter);
    }

    [Fact(DisplayName = "Без програми команд хуки не ставляться")]
    public async Task Install_WhenProgramIsMissing()
    {
        string program = Path.Combine(_folder.Path, "missing", "AgentCommunication.Cli");
        HookInstaller installer = HookInstallerFactory.CreateInstaller(program);

        DomainException exception = await Assert.ThrowsAsync<DomainException>(
            async () => await installer.AddHooksAsync(_root, CancellationToken.None));

        Assert.Equal(ErrorCode.Internal, exception.Code);
        Assert.False(File.Exists(_settingsPath));
    }

    public void Dispose()
    {
        _folder.Dispose();
    }

    private async Task<DomainException> AssertRefusedAsync(HookInstaller installer)
    {
        DomainException exception = await Assert.ThrowsAsync<DomainException>(
            async () => await installer.AddHooksAsync(_root, CancellationToken.None));
        Assert.Equal(ErrorCode.InvalidInput, exception.Code);
        return exception;
    }

    private string CreateProgram(string folderName)
    {
        string relativePath = Path.Combine(folderName, "AgentCommunication.Cli.exe");
        return _folder.WriteFile(relativePath, string.Empty);
    }
}
