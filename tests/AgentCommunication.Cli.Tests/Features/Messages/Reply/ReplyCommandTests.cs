using AgentCommunication.Cli.Features.Shared.Commands;
using AgentCommunication.Cli.Tests.Mocks;
using AgentCommunication.Domain.Errors;
using AgentCommunication.Protocol.Agents;
using NSubstitute;
using Xunit;

namespace AgentCommunication.Cli.Tests.Features.Messages.Reply;

public sealed class ReplyCommandTests
{
    private readonly CliFixture _cli = new();

    [Fact(DisplayName = "Відповідь доходить до фонового процесу без змін")]
    public async Task RunAsync_WhenTextIsGiven()
    {
        ReplyRequest expected = new()
        {
            Session = CliFixture.Session,
            MessageId = AgentSamples.MessageId,
            Text = AgentSamples.ReplyText,
        };

        CommandResult result = await _cli.RunAsync("reply", $"{AgentSamples.MessageId}", AgentSamples.ReplyText);

        await _cli.Host.Received().SendReplyAsync(expected, Arg.Any<CancellationToken>());
        Assert.Equal(ExitCodes.Success, result.ExitCode);
    }

    [Fact(DisplayName = "Прапорець --agreed доходить до запиту як заключне підтвердження")]
    public async Task RunAsync_WhenAgreedIsGiven()
    {
        ReplyRequest expected = new()
        {
            Session = CliFixture.Session,
            MessageId = AgentSamples.MessageId,
            Text = AgentSamples.ReplyText,
            IsAgreement = true,
        };

        CommandResult result = await _cli.RunAsync(
            "reply", $"{AgentSamples.MessageId}", "--agreed", AgentSamples.ReplyText);

        await _cli.Host.Received().SendReplyAsync(expected, Arg.Any<CancellationToken>());
        Assert.Equal(ExitCodes.Success, result.ExitCode);
    }

    [Fact(DisplayName = "Прапорець --question доходить до запиту як запитання до власника (X63)")]
    public async Task RunAsync_WhenQuestionIsAsked()
    {
        ReplyRequest expected = new()
        {
            Session = CliFixture.Session,
            MessageId = AgentSamples.MessageId,
            Text = AgentSamples.ReplyText,
            IsQuestion = true,
        };

        CommandResult result = await _cli.RunAsync(
            "reply", $"{AgentSamples.MessageId}", "--question", AgentSamples.ReplyText);

        await _cli.Host.Received().SendReplyAsync(expected, Arg.Any<CancellationToken>());
        Assert.Equal(ExitCodes.Success, result.ExitCode);
    }

    [Fact(DisplayName = "Відхилений текст, схожий на заявку: видно пояснення фонового процесу, stdout порожній")]
    public async Task RunAsync_WhenHostRejectsText()
    {
        const string claimLikeText = "Беру: вихід учасника";
        const string explanation = "Текст схожий на заявку: для неї є окрема команда.";
        DomainException exception = new(ErrorCode.InvalidInput, explanation);
        _cli.Host
            .SendReplyAsync(Arg.Any<ReplyRequest>(), Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromException(exception));

        CommandResult result = await _cli.RunAsync("reply", $"{AgentSamples.MessageId}", claimLikeText);

        Assert.Equal(ExitCodes.UsageError, result.ExitCode);
        Assert.Contains(explanation, result.Diagnostic);
        Assert.Empty(result.Output);
    }

    [Theory(DisplayName = "Порожній текст, текст без лапок, поганий id чи запитання разом із підтвердженням — код 2, нічого не надіслано")]
    [InlineData("reply", "125")]
    [InlineData("reply", "125", "  ")]
    [InlineData("reply", "125", "два", "слова")]
    [InlineData("reply", "abc", "текст")]
    [InlineData("reply", "125", "--agreed", "--question", "текст")]
    public async Task RunAsync_WhenArgumentsAreInvalid(params string[] arguments)
    {
        CommandResult result = await _cli.RunAsync(arguments);

        await _cli.Host.DidNotReceive().SendReplyAsync(Arg.Any<ReplyRequest>(), Arg.Any<CancellationToken>());
        Assert.Equal(ExitCodes.UsageError, result.ExitCode);
    }
}
