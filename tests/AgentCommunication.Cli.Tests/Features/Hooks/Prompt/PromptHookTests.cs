using AgentCommunication.Cli.Features.Shared.Commands;
using AgentCommunication.Cli.Tests.Mocks;
using AgentCommunication.Domain.Claims;
using AgentCommunication.Domain.Errors;
using AgentCommunication.Protocol.Agents;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Xunit;

namespace AgentCommunication.Cli.Tests.Features.Hooks.Prompt;

public sealed class PromptHookTests
{
    private const string EventName = "UserPromptSubmit";
    private const string HookName = "prompt";
    private const string ReminderMark = "немає чинної заявки";
    private const string PromptText = "таємний-запит-людини";
    private const string Input = $$"""
        {"session_id":"session-1","cwd":"/work/family-app","prompt":"{{PromptText}}"}
        """;

    private readonly CliFixture _cli = new();

    [Fact(DisplayName = "Чат без заявки: пропозиція в один рядок із готовою командою, без тексту запиту")]
    public async Task FindContextAsync_WhenChatHasNoClaim()
    {
        _cli.SetOwnClaims();
        _cli.SetNewMessages();

        CommandResult result = await _cli.RunHookAsync(HookName, Input);

        string? context = HookOutputReader.ReadContext(result, EventName);
        Assert.Contains($"{CliFixture.ProgramCall} claim --session {CliFixture.SessionId}", context);
        Assert.Contains("скілі agentcomm", context);
        Assert.Contains("для питань не потрібно", context);
        Assert.DoesNotContain("\n", context);
        Assert.DoesNotContain(PromptText, context);
        Assert.Empty(result.Diagnostic);
    }

    [Fact(DisplayName = "Заявка є, нових повідомлень немає: повна тиша")]
    public async Task FindContextAsync_WhenChatHasClaimAndNoMessages()
    {
        Claim claim = AgentSamples.BuildClaim(AgentSamples.ClaimId);
        _cli.SetOwnClaims(claim);
        _cli.SetNewMessages();

        CommandResult result = await _cli.RunHookAsync(HookName, Input);

        Assert.Equal(ExitCodes.Success, result.ExitCode);
        Assert.Empty(result.Output);
        Assert.Empty(result.Diagnostic);
    }

    [Fact(DisplayName = "Заявка є: нові повідомлення показано без пропозиції")]
    public async Task FindContextAsync_WhenChatHasClaimAndMessages()
    {
        Claim claim = AgentSamples.BuildClaim(AgentSamples.ClaimId);
        InboxMessage reply = AgentSamples.BuildReply();
        _cli.SetOwnClaims(claim);
        _cli.SetNewMessages(reply);

        CommandResult result = await _cli.RunHookAsync(HookName, Input);

        string? context = HookOutputReader.ReadContext(result, EventName);
        Assert.Contains(AgentSamples.ReplyText, context);
        Assert.DoesNotContain(ReminderMark, context);
    }

    [Fact(DisplayName = "Заявки немає, повідомлення є: видно і пропозицію, і повідомлення")]
    public async Task FindContextAsync_WhenChatHasMessagesOnly()
    {
        InboxMessage reply = AgentSamples.BuildReply();
        _cli.SetOwnClaims();
        _cli.SetNewMessages(reply);

        CommandResult result = await _cli.RunHookAsync(HookName, Input);

        string? context = HookOutputReader.ReadContext(result, EventName);
        Assert.Contains(ReminderMark, context);
        Assert.Contains(AgentSamples.ReplyText, context);
    }

    [Fact(DisplayName = "Telegram без зв'язку: отримані раніше повідомлення однаково показано, пропозиції немає")]
    public async Task FindContextAsync_WhenNotConnected()
    {
        DomainException exception = new(ErrorCode.NotConnected, "немає зв'язку");
        InboxMessage reply = AgentSamples.BuildReply();
        _cli.Host.GetOwnClaimsAsync(CliFixture.Session, Arg.Any<CancellationToken>()).ThrowsAsync(exception);
        _cli.SetNewMessages(reply);

        CommandResult result = await _cli.RunHookAsync(HookName, Input);

        string? context = HookOutputReader.ReadContext(result, EventName);
        Assert.Contains(AgentSamples.ReplyText, context);
        Assert.DoesNotContain(ReminderMark, context);
    }

    [Fact(DisplayName = "Заявки невідомі через збій: хук мовчить, а повідомлення лишаються в черзі")]
    public async Task FindContextAsync_WhenOwnClaimsFail()
    {
        DomainException exception = new(ErrorCode.Internal, "збій");
        _cli.Host.GetOwnClaimsAsync(CliFixture.Session, Arg.Any<CancellationToken>()).ThrowsAsync(exception);

        CommandResult result = await _cli.RunHookAsync(HookName, Input);

        await _cli.Host.DidNotReceive().ReadNewMessagesAsync(Arg.Any<AgentSession>(), Arg.Any<CancellationToken>());
        Assert.Equal(ExitCodes.Success, result.ExitCode);
        Assert.Empty(result.Output);
    }
}
