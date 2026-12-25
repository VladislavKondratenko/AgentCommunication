using AgentCommunication.Cli.Features.Shared.Commands;
using AgentCommunication.Cli.Tests.Mocks;
using AgentCommunication.Protocol.Agents;
using Xunit;

namespace AgentCommunication.Cli.Tests.Features.Hooks.SessionStart;

public sealed class SessionStartHookTests
{
    private const string Input = """{"session_id":"session-1","cwd":"/work/family-app","source":"startup"}""";

    private readonly CliFixture _cli = new();

    [Theory(DisplayName = "Агент отримує id чату, команду фонового очікування й пропущені повідомлення обома мовами")]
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
        Assert.Contains($"{CliFixture.ProgramCall} wait --session {CliFixture.SessionId}", context);
        Assert.Contains("run_in_background: true", context);
        Assert.Contains(AgentSamples.ReplyText, context);
    }
}
