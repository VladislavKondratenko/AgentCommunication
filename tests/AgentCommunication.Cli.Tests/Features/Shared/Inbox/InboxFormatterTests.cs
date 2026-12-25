using AgentCommunication.Cli.Features.Shared.Commands;
using AgentCommunication.Cli.Tests.Mocks;
using AgentCommunication.Protocol.Agents;
using Xunit;

namespace AgentCommunication.Cli.Tests.Features.Shared.Inbox;

public sealed class InboxFormatterTests
{
    private const string ReplyCall = $"{CliFixture.ProgramCall} reply ";
    private const string CountLabel = "твоїх відповідей у темі";
    private const string FinalAdvice = "Твоя наступна відповідь у цій темі заключна";
    private const string FinishedAdvice = "Твої відповіді в цій темі вичерпано";

    private readonly CliFixture _cli = new();

    [Fact(DisplayName = "Чужий текст стоїть у блоці, id і автор — поза ним, наприкінці — команда відповіді")]
    public async Task FormatMessages_WhenReplyArrived()
    {
        InboxMessage reply = AgentSamples.BuildReply();
        _cli.SetNewMessages(reply);

        CommandResult result = await _cli.RunAsync("inbox");

        string expectedHeader =
            $"\nПовідомлення {AgentSamples.MessageId}: відповідь на вашу заявку; автор — не ваш власник";
        Assert.Contains(expectedHeader, result.Output);
        Assert.Contains($"\n> Текст: {AgentSamples.ReplyText}\n", result.Output);
        Assert.Contains($"{CliFixture.ProgramCall} reply --session {CliFixture.SessionId} {AgentSamples.MessageId} ", result.Output);
    }

    [Theory(DisplayName = "Хто автор задачі, сказано поза чужим блоком (X11)")]
    [InlineData(true, "\nЗадача від вашого власника")]
    [InlineData(false, "\nЗадача не від вашого власника")]
    public async Task FormatMessages_WhenTaskArrived(bool isFromOwner, string expectedAdvice)
    {
        InboxMessage task = AgentSamples.BuildMessage(InboxMessageKind.Task, "полагодити вхід");
        InboxMessage inbox = task with { IsFromOwner = isFromOwner };
        _cli.SetNewMessages(inbox);

        CommandResult result = await _cli.RunAsync("inbox");

        Assert.Contains(expectedAdvice, result.Output);
    }

    [Theory(DisplayName = "Чому повідомлення прийшло, сказано мовою людини")]
    [InlineData(InboxMessageKind.ReplyToMessage, CliFixture.Ukrainian, "відповідь на ваше повідомлення")]
    [InlineData(InboxMessageKind.ReplyToMessage, CliFixture.English, "reply to your message")]
    [InlineData(InboxMessageKind.OverlappingClaim, CliFixture.Ukrainian, "заявка, що перетинається з вашою")]
    [InlineData(InboxMessageKind.OverlappingClaim, CliFixture.English, "a claim that overlaps with yours")]
    [InlineData(InboxMessageKind.PersonMessage, CliFixture.Ukrainian, "людина написала в групу")]
    [InlineData(InboxMessageKind.PersonMessage, CliFixture.English, "a person wrote in the group")]
    [InlineData(InboxMessageKind.ClaimNews, CliFixture.Ukrainian, "новини про чужу заявку")]
    [InlineData(InboxMessageKind.ClaimNews, CliFixture.English, "news about another chat's claim")]
    public async Task FormatMessages_WhenKindVaries(InboxMessageKind kind, string cultureName, string expected)
    {
        InboxMessage inbox = AgentSamples.BuildMessage(kind, AgentSamples.ReplyText);
        _cli.SetLanguage(cultureName);
        _cli.SetNewMessages(inbox);

        CommandResult result = await _cli.RunAsync("inbox");

        Assert.Contains($"{AgentSamples.MessageId}: {expected};", result.Output);
    }

    [Theory(DisplayName = "Порада за видом: людині відповідають за потреби, для новин готової команди немає (X44)")]
    [InlineData(InboxMessageKind.PersonMessage, "\nВідповідай, лише якщо від тебе щось потрібно", true)]
    [InlineData(InboxMessageKind.ClaimNews, "\nЛише до відома: відповідати не треба", false)]
    public async Task FormatMessages_WhenOrchestratorIsAddressed(
        InboxMessageKind kind, string expectedAdvice, bool isReplyOffered)
    {
        InboxMessage inbox = AgentSamples.BuildMessage(kind, AgentSamples.ReplyText);
        _cli.SetNewMessages(inbox);

        CommandResult result = await _cli.RunAsync("inbox");

        bool hasReplyLine = result.Output.Contains(ReplyCall, StringComparison.Ordinal);
        Assert.Contains(expectedAdvice, result.Output);
        Assert.Equal(isReplyOffered, hasReplyLine);
    }

    [Theory(DisplayName = "Лік своїх відповідей у темі: попередження на передостанній, без команди після останньої (X45)")]
    [InlineData(1, null, true)]
    [InlineData(3, null, true)]
    [InlineData(4, FinalAdvice, true)]
    [InlineData(5, FinishedAdvice, false)]
    [InlineData(6, FinishedAdvice, false)]
    public async Task FormatMessages_WhenRepliesAreCounted(int ownReplyCount, string? expectedAdvice, bool isReplyOffered)
    {
        InboxMessage inbox = AgentSamples.BuildReply() with { OwnReplyCount = ownReplyCount };
        _cli.SetNewMessages(inbox);

        CommandResult result = await _cli.RunAsync("inbox");

        string? advice = FindLimitAdvice(result.Output);
        bool hasReplyLine = result.Output.Contains(ReplyCall, StringComparison.Ordinal);
        Assert.Contains($"UTC; {CountLabel}: {ownReplyCount} з 5\n", result.Output);
        Assert.Equal(expectedAdvice, advice);
        Assert.Equal(isReplyOffered, hasReplyLine);
    }

    [Fact(DisplayName = "Своїх відповідей у темі ще немає: про лік ні слова")]
    public async Task FormatMessages_WhenNoOwnReplies()
    {
        InboxMessage reply = AgentSamples.BuildReply();
        _cli.SetNewMessages(reply);

        CommandResult result = await _cli.RunAsync("inbox");

        string? advice = FindLimitAdvice(result.Output);
        Assert.DoesNotContain(CountLabel, result.Output);
        Assert.Null(advice);
        Assert.Contains(ReplyCall, result.Output);
    }

    private static string? FindLimitAdvice(string output)
    {
        string[] advices = [FinalAdvice, FinishedAdvice];

        return advices.SingleOrDefault(x => output.Contains(x, StringComparison.Ordinal));
    }
}
