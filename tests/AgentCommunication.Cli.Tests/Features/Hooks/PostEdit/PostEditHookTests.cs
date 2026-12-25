using AgentCommunication.Cli.Features.Shared.Commands;
using AgentCommunication.Cli.Tests.Mocks;
using AgentCommunication.Protocol.Agents;
using NSubstitute;
using Xunit;

namespace AgentCommunication.Cli.Tests.Features.Hooks.PostEdit;

public sealed class PostEditHookTests
{
    private const string HookName = "post-edit";
    private const string Input = """
        {"session_id":"session-1","cwd":"/work/family-app","tool_name":"Edit","tool_input":{"file_path":"/a.cs"}}
        """;
    private const string SubagentInput = """
        {"session_id":"session-1","cwd":"/work/family-app","agent_id":"agent-1","tool_name":"Edit"}
        """;

    private readonly CliFixture _cli = new();

    [Fact(DisplayName = "Непрочитані повідомлення стають контекстом")]
    public async Task FindContextAsync_WhenMessagesAreUnread()
    {
        InboxMessage reply = AgentSamples.BuildReply();
        _cli.SetNewMessages(reply);

        CommandResult result = await _cli.RunHookAsync(HookName, Input);

        string? context = HookOutputReader.ReadContext(result, "PostToolUse");
        Assert.Contains(AgentSamples.ReplyText, context);
    }

    [Fact(DisplayName = "Непрочитаного немає: хук мовчить")]
    public async Task FindContextAsync_WhenNoMessages()
    {
        _cli.SetNewMessages();

        CommandResult result = await _cli.RunHookAsync(HookName, Input);

        Assert.Equal(ExitCodes.Success, result.ExitCode);
        Assert.Empty(result.Output);
        Assert.Empty(result.Diagnostic);
    }

    [Fact(DisplayName = "Зміна в сабагенті не забирає повідомлень головного чату")]
    public async Task FindContextAsync_WhenSubagentEdits()
    {
        CommandResult result = await _cli.RunHookAsync(HookName, SubagentInput);

        await _cli.Host.DidNotReceive().ReadNewMessagesAsync(Arg.Any<AgentSession>(), Arg.Any<CancellationToken>());
        Assert.Empty(result.Output);
    }
}
