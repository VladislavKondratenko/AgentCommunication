using AgentCommunication.Cli.Features.Shared.Commands;
using AgentCommunication.Cli.Tests.Mocks;
using AgentCommunication.Domain.Claims;
using AgentCommunication.Protocol.Agents;
using NSubstitute;
using Xunit;

namespace AgentCommunication.Cli.Tests.Features.Hooks.SessionStart;

public sealed class SessionStartHookTests : IDisposable
{
    private const string Input = """{"session_id":"session-1","cwd":"/work/family-app","source":"startup"}""";

    private readonly CliFixture _cli = new();
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("agentcomm cli-");

    [Theory(DisplayName = "Агент отримує id чату, команду читання без фонового очікування й пропущені повідомлення")]
    [InlineData(CliFixture.Ukrainian, "нічого не забороняє")]
    [InlineData(CliFixture.English, "forbids nothing")]
    public async Task FindContextAsync_WhenMessagesAreUnread(string cultureName, string expectedTone)
    {
        InboxMessage reply = AgentSamples.BuildReply();
        _cli.SetLanguage(cultureName);
        _cli.SetNewMessages(reply);

        CommandResult result = await _cli.RunHookAsync("session-start", Input);

        string? context = HookOutputReader.ReadContext(result, "SessionStart");
        Assert.Contains(expectedTone, context);
        Assert.Contains($"{CliFixture.ProgramCall} inbox --session {CliFixture.SessionId}", context);
        Assert.Contains($"{CliFixture.ProgramCall} orchestrator --session {CliFixture.SessionId}", context);
        Assert.DoesNotContain("run_in_background", context);
        Assert.Contains(AgentSamples.ReplyText, context);
    }

    [Theory(DisplayName = "Другий рядок — порада про скіл із повним шляхом у лапках; без файла поруч шляху немає")]
    [InlineData(CliFixture.Ukrainian, "скористайся скілом agentcomm", true)]
    [InlineData(CliFixture.English, "use the agentcomm skill", true)]
    [InlineData(CliFixture.Ukrainian, "скористайся скілом agentcomm", false)]
    [InlineData(CliFixture.English, "use the agentcomm skill", false)]
    public async Task FindContextAsync_WhenSkillIsNearby(string cultureName, string expectedAdvice, bool isPresent)
    {
        string programPath = Path.Combine(_folder.FullName, "AgentCommunication.Cli");
        string skillPath = Path.Combine(_folder.FullName, "skill", "SKILL.md");
        string unifiedPath = skillPath.Replace(Path.DirectorySeparatorChar, '/');
        if (isPresent)
        {
            _folder.CreateSubdirectory("skill");
            await File.WriteAllTextAsync(skillPath, string.Empty);
        }

        _cli.SetLanguage(cultureName);
        _cli.SetProgramPath(programPath);
        _cli.SetNewMessages();

        CommandResult result = await _cli.RunHookAsync("session-start", Input);

        string? context = HookOutputReader.ReadContext(result, "SessionStart");
        string advice = context?.Split('\n')[1] ?? string.Empty;
        bool hasPath = advice.Contains($"\"{unifiedPath}\"", StringComparison.Ordinal);
        bool mentionsFile = context?.Contains("SKILL.md", StringComparison.Ordinal) is true;
        Assert.Contains(expectedAdvice, advice, StringComparison.Ordinal);
        Assert.Equal(isPresent, hasPath);
        Assert.Equal(isPresent, mentionsFile);
    }

    [Theory(DisplayName = "Є нова версія — чат має один рядок про неї; немає — жодного слова (X51)")]
    [InlineData(CliFixture.Ukrainian, "«Оновити»", "9.9.9")]
    [InlineData(CliFixture.English, "\"Update\" button", "9.9.9")]
    [InlineData(CliFixture.Ukrainian, "«Оновити»", null)]
    public async Task FindContextAsync_WhenVersionIsKnown(string cultureName, string expectedAdvice, string? newVersion)
    {
        _cli.SetLanguage(cultureName);
        _cli.VersionNews.FindNewVersion().Returns(newVersion);

        CommandResult result = await _cli.RunHookAsync("session-start", Input);

        string[] lines = HookOutputReader.ReadContext(result, "SessionStart")?.Split('\n') ?? [];
        string? advice = lines.SingleOrDefault(x => x.Contains(expectedAdvice, StringComparison.Ordinal));
        bool hasVersion = advice?.Contains("9.9.9", StringComparison.Ordinal) is true;
        bool isExpected = newVersion is not null;
        Assert.Equal(isExpected, hasVersion);
    }

    [Fact(DisplayName = "Заявки читаються до повідомлень: прочитане зникає з черги; у тексті повідомлення перші")]
    public async Task FindContextAsync_WhenClaimsAndMessagesExist()
    {
        Claim claim = AgentSamples.BuildClaim(AgentSamples.ClaimId);
        InboxMessage reply = AgentSamples.BuildReply();
        _cli.SetActiveClaims(claim);
        _cli.SetNewMessages(reply);

        CommandResult result = await _cli.RunHookAsync("session-start", Input);

        string context = HookOutputReader.ReadContext(result, "SessionStart") ?? string.Empty;
        int claimIndex = context.IndexOf(claim.Details.Summary, StringComparison.Ordinal);
        int messageIndex = context.IndexOf(AgentSamples.ReplyText, StringComparison.Ordinal);
        Assert.InRange(messageIndex, 0, claimIndex);
        Received.InOrder(() =>
        {
            _cli.Host.GetOwnClaimsAsync(CliFixture.Session, Arg.Any<CancellationToken>());
            _cli.Host.GetActiveClaimsAsync(CliFixture.Session, Arg.Any<CancellationToken>());
            _cli.Host.GetOwnClaimsAsync(CliFixture.Session, Arg.Any<CancellationToken>());
            _cli.Host.ReadNewMessagesAsync(CliFixture.Session, Arg.Any<CancellationToken>());
        });
    }

    public void Dispose()
    {
        _folder.Delete(recursive: true);
    }
}
