using AgentCommunication.Cli.Features.Shared.Commands;
using AgentCommunication.Cli.Tests.Mocks;
using AgentCommunication.Protocol.Agents;
using NSubstitute;
using Xunit;

namespace AgentCommunication.Cli.Tests.Features.Images.Send;

public sealed class SendImageCommandTests
{
    private const string FileName = "scheme.png";
    private const string Caption = "Схема модулів";

    private static readonly string Folder = Path.Combine(Path.GetTempPath(), "family-app");
    private static readonly string FullPath = Path.Combine(Folder, "docs", FileName);

    private readonly CliFixture _cli = new();
    private readonly AgentSession _session = CliFixture.Session with { Folder = Folder };

    public SendImageCommandTests()
    {
        _cli.SetCurrentFolder(Folder);
    }

    [Fact(DisplayName = "Відносний шлях стає повним від поточної теки; успіх — короткий рядок (X53)")]
    public async Task RunAsync_WhenPathIsRelative()
    {
        SendImageRequest expected = new() { Session = _session, FilePath = FullPath, Caption = Caption };

        CommandResult result = await _cli.RunAsync("send-image", "--file", $"docs/{FileName}", "--caption", Caption);

        await _cli.Host.Received().SendImageAsync(expected, Arg.Any<CancellationToken>());
        Assert.Equal(ExitCodes.Success, result.ExitCode);
        Assert.Equal("Зображення надіслано.", result.Output);
    }

    [Fact(DisplayName = "Повний шлях не змінюється, --reply-to доходить до фонового процесу")]
    public async Task RunAsync_WhenReplyToIsGiven()
    {
        SendImageRequest expected = new()
        {
            Session = _session,
            FilePath = FullPath,
            Caption = Caption,
            ReplyToId = AgentSamples.MessageId,
        };

        CommandResult result = await _cli.RunAsync(
            "send-image", "--file", FullPath, "--caption", Caption, "--reply-to", $"{AgentSamples.MessageId}");

        await _cli.Host.Received().SendImageAsync(expected, Arg.Any<CancellationToken>());
        Assert.Equal(ExitCodes.Success, result.ExitCode);
    }

    [Theory(DisplayName = "Порожній чи відсутній шлях або підпис, поганий id — код 2, нічого не надіслано")]
    [InlineData("send-image", "--file", "a.png")]
    [InlineData("send-image", "--caption", "схема")]
    [InlineData("send-image", "--file", " ", "--caption", "схема")]
    [InlineData("send-image", "--file", "a.png", "--caption", "  ")]
    [InlineData("send-image", "--file", "a.png", "--caption", "схема", "--reply-to", "abc")]
    [InlineData("send-image", "--file", "a.png", "--file", "b.png", "--caption", "схема")]
    public async Task RunAsync_WhenArgumentsAreInvalid(params string[] arguments)
    {
        CommandResult result = await _cli.RunAsync(arguments);

        await _cli.Host.DidNotReceive().SendImageAsync(Arg.Any<SendImageRequest>(), Arg.Any<CancellationToken>());
        Assert.Equal(ExitCodes.UsageError, result.ExitCode);
    }
}
