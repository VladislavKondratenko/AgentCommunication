using AgentCommunication.Cli.Features.Shared.Commands;
using AgentCommunication.Cli.Tests.Mocks;
using AgentCommunication.Domain.Claims;
using AgentCommunication.Protocol.Agents;
using NSubstitute;
using Xunit;

namespace AgentCommunication.Cli.Tests.Features.Claims.Submit;

public sealed class ClaimCommandTests
{
    private const string Summary = "вихід учасника";
    private const string Branch = "feature/leave";
    private const string FirstPath = "src/Families";
    private const string SecondPath = "web/Family";
    private const long OwnClaimId = 130;

    private static readonly string[] ValidArguments =
        ["claim", "--summary", Summary, "--zone", FirstPath, "--zone", SecondPath, "--branch", Branch];

    private readonly CliFixture _cli = new();

    [Fact(DisplayName = "Усі поля заявки доходять до фонового процесу разом із чатом")]
    public async Task RunAsync_WhenAllFieldsAreGiven()
    {
        const string contract = "API";
        const string decision = "X63";
        const string roadmapItem = "1.3";
        string[] zone = [FirstPath, SecondPath];
        SubmitClaimRequest? sent = null;
        SubmitClaimResult submitted = new() { ClaimId = OwnClaimId, AreOverlapsKnown = true };
        _cli.Host
            .SubmitClaimAsync(Arg.Any<SubmitClaimRequest>(), Arg.Any<CancellationToken>())
            .Returns(submitted)
            .AndDoes(call => sent = call.Arg<SubmitClaimRequest>());

        CommandResult result = await _cli.RunAsync(
            [.. ValidArguments, "--contract", contract, "--decision", decision, "--roadmap", roadmapItem]);

        ClaimDetails? details = sent?.Details;
        Assert.Equal(ExitCodes.Success, result.ExitCode);
        Assert.Contains($"Заявку {OwnClaimId} надіслано", result.Output);
        Assert.Contains("Перетинів з іншими заявками немає", result.Output);
        Assert.Equal(CliFixture.Session, sent?.Session);
        Assert.Equal(Summary, details?.Summary);
        Assert.Equal(Branch, details?.Branch);
        Assert.Equal(zone, details?.Zone);
        Assert.Equal([contract], details?.Contracts);
        Assert.Equal([decision], details?.Decisions);
        Assert.Equal([roadmapItem], details?.RoadmapItems);
    }

    [Theory(DisplayName = "Контекст доходить до фонового процесу; без нього заявка теж приймається")]
    [InlineData("зараз цього немає", "--context", "зараз цього немає")]
    [InlineData("")]
    public async Task RunAsync_WhenContextIsOptional(string expected, params string[] contextArguments)
    {
        SubmitClaimResult submitted = new() { ClaimId = OwnClaimId, AreOverlapsKnown = true };
        _cli.Host.SubmitClaimAsync(Arg.Any<SubmitClaimRequest>(), Arg.Any<CancellationToken>()).Returns(submitted);

        CommandResult result = await _cli.RunAsync([.. ValidArguments, .. contextArguments]);

        SubmitClaimRequest sent = _cli.Host.ReceivedCalls().Single().GetArguments().OfType<SubmitClaimRequest>().Single();
        Assert.Equal(expected, sent.Details.Context);
        Assert.Equal(ExitCodes.Success, result.ExitCode);
    }

    [Theory(DisplayName = "Перетин: код 0, видно з ким, що спільне й чия заявка раніша")]
    [InlineData(OwnClaimId - 1, "Перетин із ранішою заявкою: файли")]
    [InlineData(OwnClaimId + 1, "Перетин із пізнішою заявкою: файли")]
    public async Task RunAsync_WhenClaimsOverlap(long otherId, string expectedHeadline)
    {
        ClaimOverlap overlap = new()
        {
            Other = AgentSamples.BuildClaim(otherId),
            Kinds = [OverlapKind.File],
            SharedItems = [FirstPath],
        };
        SubmitClaimResult submitted = new() { ClaimId = OwnClaimId, AreOverlapsKnown = true, Overlaps = [overlap] };
        _cli.Host.SubmitClaimAsync(Arg.Any<SubmitClaimRequest>(), Arg.Any<CancellationToken>()).Returns(submitted);

        CommandResult result = await _cli.RunAsync(ValidArguments);

        Assert.Equal(ExitCodes.Success, result.ExitCode);
        Assert.Contains(expectedHeadline, result.Output);
        Assert.Contains($"Заявка {otherId}", result.Output);
        Assert.Contains($"> Автор: {AgentSamples.AuthorName}", result.Output);
        Assert.Contains($"> Спільне: {FirstPath}", result.Output);
    }

    [Fact(DisplayName = "Перетини не перевірено: код 0, номер заявки, порада переглянути заявки й не подавати вдруге (A7)")]
    public async Task RunAsync_WhenOverlapsAreUnknown()
    {
        SubmitClaimResult submitted = new() { ClaimId = OwnClaimId, AreOverlapsKnown = false };
        _cli.Host.SubmitClaimAsync(Arg.Any<SubmitClaimRequest>(), Arg.Any<CancellationToken>()).Returns(submitted);

        CommandResult result = await _cli.RunAsync(ValidArguments);

        Assert.Equal(ExitCodes.Success, result.ExitCode);
        Assert.Contains($"Заявку {OwnClaimId} надіслано", result.Output);
        Assert.Contains("Перетини не перевірено", result.Output);
        Assert.Contains("вдруге її не подавайте", result.Output);
        Assert.Contains($"{CliFixture.ProgramCall} claims --session {CliFixture.SessionId}", result.Output);
        Assert.DoesNotContain("Перетинів з іншими заявками немає", result.Output);
    }

    [Theory(DisplayName = "Неповна чи неправильна заявка — код 2, фоновий процес не викликано")]
    [InlineData("claim", "--zone", FirstPath, "--branch", Branch)]
    [InlineData("claim", "--summary", Summary, "--branch", Branch)]
    [InlineData("claim", "--summary", Summary, "--zone", FirstPath)]
    [InlineData("claim", "--summary", " ", "--zone", FirstPath, "--branch", Branch)]
    [InlineData("claim", "--summary", Summary, "--zone", "../other", "--branch", Branch)]
    [InlineData("claim", "--summary", Summary, "--zone", "C:/work", "--branch", Branch)]
    [InlineData("claim", "--summary", Summary, "--zone", "a,b", "--branch", Branch)]
    public async Task RunAsync_WhenClaimIsInvalid(params string[] arguments)
    {
        CommandResult result = await _cli.RunAsync(arguments);

        await _cli.Host.DidNotReceive().SubmitClaimAsync(Arg.Any<SubmitClaimRequest>(), Arg.Any<CancellationToken>());
        Assert.Equal(ExitCodes.UsageError, result.ExitCode);
    }
}
