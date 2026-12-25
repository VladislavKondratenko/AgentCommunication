using AgentCommunication.Cli.Features.Shared.Commands;
using AgentCommunication.Cli.Tests.Mocks;
using AgentCommunication.Protocol.Agents;
using Xunit;

namespace AgentCommunication.Cli.Tests.Features.Shared.Inbox;

public sealed class InboxFormatterTests
{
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
    public async Task FormatMessages_WhenKindVaries(InboxMessageKind kind, string cultureName, string expected)
    {
        InboxMessage inbox = AgentSamples.BuildMessage(kind, AgentSamples.ReplyText);
        _cli.SetLanguage(cultureName);
        _cli.SetNewMessages(inbox);

        CommandResult result = await _cli.RunAsync("inbox");

        Assert.Contains($"{AgentSamples.MessageId}: {expected};", result.Output);
    }
}
