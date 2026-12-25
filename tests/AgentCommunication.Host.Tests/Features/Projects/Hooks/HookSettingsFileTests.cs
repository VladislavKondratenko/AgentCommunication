using System.Runtime.Versioning;
using System.Text.Json.Nodes;
using AgentCommunication.Domain.Errors;
using AgentCommunication.Host.Features.Projects.Hooks;
using AgentCommunication.Host.Tests.Features.Projects.Mocks;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Projects.Hooks;

public sealed class HookSettingsFileTests : IDisposable
{
    private const string OwnKey = "own";
    private const string PermissionKey = "permissions";
    private const string SettingsFile = "repo/.claude/settings.local.json";

    private readonly TemporaryFolder _folder = new();
    private readonly HookSettingsFile _file = new();

    [Fact(DisplayName = "Тека .claude, що веде за межі репозиторію, — відмова, і назовні нічого не з'являється")]
    public async Task Update_WhenFolderIsLinked()
    {
        string root = _folder.CreateFolder("repo");
        string outside = _folder.CreateFolder("outside");
        string link = Path.Combine(root, ".claude");
        await FolderLink.CreateAsync(link, outside);

        DomainException exception = await Assert.ThrowsAsync<DomainException>(
            async () => await _file.UpdateAsync(root, AddOwnValue, CancellationToken.None));

        string[] outsideFiles = Directory.GetFiles(outside);
        // Рекурсивне прибирання тимчасової теки не вміє видаляти junction.
        Directory.Delete(link);
        Assert.Equal(ErrorCode.InvalidInput, exception.Code);
        Assert.Empty(outsideFiles);
    }

    [Fact(DisplayName = "Дозвіл, дописаний іншою програмою під час зміни, не втрачається")]
    public async Task Update_WhenFileChangesMeanwhile()
    {
        string root = _folder.CreateFolder("repo");
        string path = _folder.WriteFile(SettingsFile, "{}");
        int callCount = 0;

        await _file.UpdateAsync(root, ChangeWhileOtherProgramWrites, CancellationToken.None);

        JsonObject? settings = await _file.LoadAsync(root, CancellationToken.None);
        Assert.Equal(2, callCount);
        Assert.True(settings?.ContainsKey(PermissionKey));
        Assert.True(settings?.ContainsKey(OwnKey));

        void ChangeWhileOtherProgramWrites(JsonObject current)
        {
            callCount++;
            AddOwnValue(current);
            if (callCount == 1)
            {
                File.WriteAllText(path, """{ "permissions": {} }""");
            }
        }
    }

    [Fact(DisplayName = "Файл змінюють безупинно — відмова, чужий вміст цілий, тимчасового файла немає")]
    public async Task Update_WhenFileKeepsChanging()
    {
        string root = _folder.CreateFolder("repo");
        string path = _folder.WriteFile(SettingsFile, "{}");
        int version = 0;

        DomainException exception = await Assert.ThrowsAsync<DomainException>(
            async () => await _file.UpdateAsync(root, ChangeWhileOtherProgramWrites, CancellationToken.None));

        string[] files = Directory.GetFiles(Path.Combine(root, ".claude"));
        string content = await File.ReadAllTextAsync(path);
        Assert.Equal(ErrorCode.InvalidInput, exception.Code);
        Assert.Equal($$"""{ "version": {{version}} }""", content);
        Assert.Single(files);

        void ChangeWhileOtherProgramWrites(JsonObject current)
        {
            version++;
            AddOwnValue(current);
            File.WriteAllText(path, $$"""{ "version": {{version}} }""");
        }
    }

    [UnixFact(DisplayName = "Заміна зберігає права файла")]
    [UnsupportedOSPlatform("windows")]
    public async Task Update_WhenFileIsPrivate()
    {
        const UnixFileMode ownerOnly = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        string root = _folder.CreateFolder("repo");
        string path = _folder.WriteFile(SettingsFile, "{}");
        File.SetUnixFileMode(path, ownerOnly);

        await _file.UpdateAsync(root, AddOwnValue, CancellationToken.None);

        UnixFileMode mode = File.GetUnixFileMode(path);
        Assert.Equal(ownerOnly, mode);
    }

    public void Dispose()
    {
        _folder.Dispose();
    }

    private static void AddOwnValue(JsonObject settings)
    {
        settings[OwnKey] = true;
    }
}
