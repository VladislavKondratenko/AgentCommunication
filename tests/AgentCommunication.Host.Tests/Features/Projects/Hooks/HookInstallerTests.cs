using System.Text.Json.Nodes;
using AgentCommunication.Host.Features.Projects.Hooks;
using AgentCommunication.Host.Tests.Features.Projects.Mocks;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Projects.Hooks;

public sealed class HookInstallerTests : IDisposable
{
    private const string SettingsFile = "repo/.claude/settings.local.json";
    private const string ExcludeFile = "repo/.git/info/exclude";
    private const string ExcludeLine = "/.claude/settings.local.json";
    private const string ExcludeTemporaryLine = "/.claude/settings.local.json.agentcomm.tmp";
    private const string ExcludeSkillLine = "/.claude/skills/agentcomm/SKILL.md";
    private const string ExcludeTemporarySkillLine = "/.claude/skills/agentcomm/SKILL.md.agentcomm.tmp";
    private const string ForeignSettings = """
        {
          "model": "opus",
          "note": "українською",
          "hooks": {
            "PostToolUse": [
              {
                "matcher": "Bash",
                "hooks": [ { "type": "command", "command": "echo hook" } ]
              }
            ],
            "Stop": []
          }
        }
        """;

    private static readonly string[] OwnExcludeLines =
        [ExcludeSkillLine, ExcludeTemporarySkillLine, ExcludeLine, ExcludeTemporaryLine];

    private readonly TemporaryFolder _folder = new();
    private readonly string _root;
    private readonly string _settingsPath;

    public HookInstallerTests()
    {
        _root = _folder.CreateFolder("repo");
        _folder.CreateFolder("repo/.git");
        _settingsPath = Path.Combine(_folder.Path, SettingsFile);
    }

    [Fact(DisplayName = "Ставляться рівно три хуки; шлях із пробілом іде без лапок, аргументи — окремо")]
    public async Task Install_WhenFileIsMissing()
    {
        const string expectedNames = "PostToolUse,SessionStart,UserPromptSubmit";
        string program = CreateProgram("my tools");
        HookInstaller installer = HookInstallerFactory.CreateInstaller(program);

        await installer.AddHooksAsync(_root, CancellationToken.None);

        JsonObject hooks = LoadHooks();
        JsonNode? group = hooks["PostToolUse"]?[0];
        JsonNode? handler = group?["hooks"]?[0];
        IEnumerable<string> eventNames = hooks.Select(x => x.Key).Order(StringComparer.Ordinal);
        string names = string.Join(',', eventNames);
        string? matcher = FindText(group, "matcher");
        string? command = FindText(handler, "command");
        string? arguments = handler?["args"]?.ToJsonString();
        bool areInstalled = await installer.HasHooksAsync(_root, CancellationToken.None);
        Assert.Equal(expectedNames, names);
        Assert.Equal("Edit|Write|NotebookEdit", matcher);
        Assert.Equal(program, command);
        Assert.Equal("""["hook","post-edit"]""", arguments);
        Assert.True(areInstalled);
    }

    [Fact(DisplayName = "Чужі налаштування й хуки переживають установку та прибирання")]
    public async Task Remove_WhenForeignHooksExist()
    {
        _folder.WriteFile(SettingsFile, ForeignSettings);
        JsonNode? expected = JsonNode.Parse(ForeignSettings);
        string program = CreateProgram("tools");
        HookInstaller installer = HookInstallerFactory.CreateInstaller(program);

        await installer.AddHooksAsync(_root, CancellationToken.None);
        JsonNode? installed = LoadSettings();
        await installer.RemoveHooksAsync(_root, CancellationToken.None);

        JsonNode? actual = LoadSettings();
        string? model = FindText(installed, "model");
        bool isRestored = JsonNode.DeepEquals(expected, actual);
        bool areInstalled = await installer.HasHooksAsync(_root, CancellationToken.None);
        Assert.Equal("opus", model);
        Assert.True(isRestored);
        Assert.False(areInstalled);
    }

    [Fact(DisplayName = "Повторна установка після перенесення програми оновлює шлях і не дублює")]
    public async Task Install_WhenProgramMoved()
    {
        string oldProgram = CreateProgram("old");
        string newProgram = CreateProgram("new");
        HookInstaller oldInstaller = HookInstallerFactory.CreateInstaller(oldProgram);
        HookInstaller newInstaller = HookInstallerFactory.CreateInstaller(newProgram);

        await oldInstaller.AddHooksAsync(_root, CancellationToken.None);
        bool areCurrentBefore = await newInstaller.HasHooksAsync(_root, CancellationToken.None);
        await newInstaller.AddHooksAsync(_root, CancellationToken.None);
        await newInstaller.AddHooksAsync(_root, CancellationToken.None);

        JsonObject hooks = LoadHooks();
        JsonNode? handler = hooks["SessionStart"]?[0]?["hooks"]?[0];
        string? command = FindText(handler, "command");
        int[] groupCounts = [.. hooks.Select(x => x.Value?.AsArray().Count ?? 0)];
        string[] excludeLines = File.ReadAllLines(Path.Combine(_folder.Path, ExcludeFile));
        Assert.False(areCurrentBefore);
        Assert.Equal([1, 1, 1], groupCounts);
        Assert.Equal(newProgram, command);
        Assert.Equal(OwnExcludeLines, excludeLines);
    }

    [Theory(DisplayName = "Нова версія утиліти оновлює застарілі хуки без дублів; чужі лишаються, скіл доставляється")]
    [InlineData("Edit|Write|NotebookEdit", "Edit")]
    [InlineData("\"timeout\": 30", "\"timeout\": 60")]
    [InlineData("post-edit", "old-command")]
    public async Task Update_WhenHooksAreOutdated(string current, string outdated)
    {
        _folder.WriteFile(SettingsFile, ForeignSettings);
        string program = CreateProgram("tools");
        HookInstaller installer = HookInstallerFactory.CreateInstaller(program);
        await installer.AddHooksAsync(_root, CancellationToken.None);
        JsonNode? expected = LoadSettings();
        string installedJson = await File.ReadAllTextAsync(_settingsPath);
        _folder.WriteFile(SettingsFile, installedJson.Replace(current, outdated));
        string skillPath = Path.Combine(_root, SkillSandbox.SkillFile);
        File.Delete(skillPath);

        await installer.UpdateAsync(_root, CancellationToken.None);

        JsonNode? actual = LoadSettings();
        bool isUpdated = JsonNode.DeepEquals(expected, actual);
        Assert.True(isUpdated);
        Assert.True(File.Exists(skillPath));
    }

    [Fact(DisplayName = "Хуки вимкнено — нова версія їх не повертає й файла не чіпає")]
    public async Task Update_WhenHooksAreOff()
    {
        _folder.WriteFile(SettingsFile, ForeignSettings);
        string program = CreateProgram("tools");
        HookInstaller installer = HookInstallerFactory.CreateInstaller(program);

        await installer.UpdateAsync(_root, CancellationToken.None);

        string settings = await File.ReadAllTextAsync(_settingsPath);
        Assert.Equal(ForeignSettings, settings);
    }

    [Theory(DisplayName = "Хуки іншої копії утиліти: наявної — не чіпаємо, видаленої — переводимо на себе")]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Update_WhenHooksBelongToOtherCopy(bool isOtherPresent)
    {
        string otherProgram = CreateProgram("other");
        string program = CreateProgram("tools");
        HookInstaller otherInstaller = HookInstallerFactory.CreateInstaller(otherProgram);
        HookInstaller installer = HookInstallerFactory.CreateInstaller(program);
        await otherInstaller.AddHooksAsync(_root, CancellationToken.None);
        if (isOtherPresent is false)
        {
            File.Delete(otherProgram);
        }

        await installer.UpdateAsync(_root, CancellationToken.None);

        bool isOwned = await installer.HasHooksAsync(_root, CancellationToken.None);
        Assert.NotEqual(isOtherPresent, isOwned);
    }

    [Fact(DisplayName = "Хук людини в нашій групі лишається після прибирання")]
    public async Task Remove_WhenForeignHandlerIsInOwnGroup()
    {
        string program = CreateProgram("tools");
        HookInstaller installer = HookInstallerFactory.CreateInstaller(program);
        await installer.AddHooksAsync(_root, CancellationToken.None);
        JsonNode? settings = LoadSettings();
        JsonObject foreignHandler = new() { ["type"] = "command", ["command"] = "echo mine" };
        settings?["hooks"]?["SessionStart"]?[0]?["hooks"]?.AsArray().Add(foreignHandler);
        string editedJson = settings?.ToJsonString() ?? string.Empty;
        _folder.WriteFile(SettingsFile, editedJson);

        await installer.RemoveHooksAsync(_root, CancellationToken.None);

        KeyValuePair<string, JsonNode?> remaining = Assert.Single(LoadHooks());
        JsonArray handlers = remaining.Value?[0]?["hooks"]?.AsArray() ?? [];
        JsonNode? handler = Assert.Single(handlers);
        string? command = FindText(handler, "command");
        Assert.Equal("echo mine", command);
    }

    [Fact(DisplayName = "Рядок у info/exclude додається після наявних")]
    public async Task Install_WhenExcludeHasNoLineEnd()
    {
        _folder.WriteFile(ExcludeFile, "*.log");
        string program = CreateProgram("tools");
        HookInstaller installer = HookInstallerFactory.CreateInstaller(program);

        await installer.AddHooksAsync(_root, CancellationToken.None);

        string[] lines = File.ReadAllLines(Path.Combine(_folder.Path, ExcludeFile));
        Assert.Equal(["*.log", .. OwnExcludeLines], lines);
    }

    public void Dispose()
    {
        _folder.Dispose();
    }

    private string CreateProgram(string folderName)
    {
        string relativePath = Path.Combine(folderName, "AgentCommunication.Cli.exe");
        return _folder.WriteFile(relativePath, string.Empty);
    }

    private static string? FindText(JsonNode? parent, string key)
    {
        return parent?[key]?.GetValue<string>();
    }

    private JsonNode? LoadSettings()
    {
        string json = File.ReadAllText(_settingsPath);
        return JsonNode.Parse(json);
    }

    private JsonObject LoadHooks()
    {
        return LoadSettings()?["hooks"]?.AsObject() ?? [];
    }
}
