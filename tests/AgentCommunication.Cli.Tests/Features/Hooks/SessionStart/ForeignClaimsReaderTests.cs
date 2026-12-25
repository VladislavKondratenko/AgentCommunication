using AgentCommunication.Cli.Features.Hooks;
using AgentCommunication.Cli.Features.Hooks.SessionStart;
using AgentCommunication.Cli.Features.Shared.Commands;
using AgentCommunication.Cli.Tests.Mocks;
using AgentCommunication.Domain.Claims;
using AgentCommunication.Domain.Errors;
using AgentCommunication.Protocol.Agents;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Xunit;

namespace AgentCommunication.Cli.Tests.Features.Hooks.SessionStart;

public sealed class ForeignClaimsReaderTests
{
    private const string Input = """{"session_id":"session-1","cwd":"/work/family-app","source":"startup"}""";
    private const string Introduction = "Зараз у роботі в інших чатах";
    private const string UnreadWarning = "Заявок інших чатів прочитати не вдалося";
    private const string RemainderNote = "Старіших заявок не показано";
    private const long FirstId = 1;
    private const long OwnId = 121;

    private readonly CliFixture _cli = new();

    [Theory(DisplayName = "Чужа заявка стоїть у чужому блоці після вступу, власної немає (X45, A5)")]
    [InlineData(CliFixture.Ukrainian, Introduction, "\n> Робота: ")]
    [InlineData(CliFixture.English, "In progress now in other chats", "\n> Work: ")]
    public async Task FindTextAsync_WhenClaimsAreActive(string cultureName, string introduction, string summaryLine)
    {
        Claim foreign = AgentSamples.BuildClaim(AgentSamples.ClaimId);
        Claim own = AgentSamples.BuildClaim(OwnId);
        _cli.SetLanguage(cultureName);
        _cli.SetActiveClaims(foreign, own);
        _cli.SetOwnClaims(own);

        string context = await ReadContextAsync();

        Assert.Contains($"\n{introduction}", context);
        Assert.Contains($" {AgentSamples.ClaimId}; ", context);
        Assert.Contains($"{summaryLine}{foreign.Details.Summary}", context);
        Assert.DoesNotContain($"{OwnId}", context);
    }

    [Fact(DisplayName = "Чужих заявок немає: про них ні слова")]
    public async Task FindTextAsync_WhenOnlyOwnClaims()
    {
        Claim own = AgentSamples.BuildClaim(OwnId);
        _cli.SetActiveClaims(own);
        _cli.SetOwnClaims(own);

        string context = await ReadContextAsync();

        Assert.DoesNotContain(Introduction, context);
        Assert.DoesNotContain(UnreadWarning, context);
    }

    [Theory(DisplayName = "Показано щонайбільше 15 найновіших заявок і скільки ще є")]
    [InlineData(ForeignClaimsReader.MaximumClaims, 0)]
    [InlineData(ForeignClaimsReader.MaximumClaims + 3, 3)]
    public async Task FindTextAsync_WhenClaimsAreMany(int claimCount, int hiddenCount)
    {
        IReadOnlyList<Claim> claims =
            [.. Enumerable.Range(0, claimCount).Select(x => AgentSamples.BuildClaim(FirstId + x)).Reverse()];
        long[] expectedIds = [.. claims.Select(x => x.Id).Order().Skip(hiddenCount)];
        _cli.SetActiveClaims([.. claims]);

        string context = await ReadContextAsync();

        long[] shownIds = [.. claims.Select(x => x.Id).Order().Where(x => IsShown(context, x))];
        bool hasRemainder = context.Contains($"{RemainderNote}: {hiddenCount}.", StringComparison.Ordinal);
        Assert.Equal(expectedIds, shownIds);
        Assert.Equal(hiddenCount > 0, hasRemainder);
    }

    [Fact(DisplayName = "Довгі заявки: показано лише найновіші, що вміщаються, і скільки ще є")]
    public async Task FindTextAsync_WhenClaimsAreLong()
    {
        const int claimCount = 5;
        const int shownCount = 2;
        const int summaryLength = ForeignClaimsReader.MaximumLength / (shownCount + 1);
        string summary = new('а', summaryLength);
        Claim[] claims =
        [
            .. Enumerable.Range(0, claimCount)
                .Select(x => AgentSamples.BuildClaim(FirstId + x))
                .Select(x => x with { Details = x.Details with { Summary = summary } }),
        ];
        _cli.SetActiveClaims(claims);

        string context = await ReadContextAsync();

        long[] shownIds = [.. claims.Select(x => x.Id).Where(x => IsShown(context, x))];
        long[] expectedIds = [.. claims.Select(x => x.Id).TakeLast(shownCount)];
        Assert.Equal(expectedIds, shownIds);
        Assert.Contains($"{RemainderNote}: {claimCount - shownCount}.", context);
    }

    [Theory(DisplayName = "Збій читання заявок: пам'ятка й повідомлення лишаються, агент знає, що заявок не прочитано (A7)")]
    [InlineData(ErrorCode.NotConnected)]
    [InlineData(ErrorCode.TelegramFailed)]
    [InlineData(ErrorCode.Internal)]
    public async Task FindTextAsync_WhenReadingFails(ErrorCode code)
    {
        DomainException exception = new(code, "збій");
        InboxMessage reply = AgentSamples.BuildReply();
        _cli.Host.GetActiveClaimsAsync(CliFixture.Session, Arg.Any<CancellationToken>()).ThrowsAsync(exception);
        _cli.SetNewMessages(reply);

        string context = await ReadContextAsync();

        Assert.Contains($"{CliFixture.ProgramCall} inbox", context);
        Assert.Contains(UnreadWarning, context);
        Assert.Contains(AgentSamples.ReplyText, context);
    }

    [Theory(DisplayName = "Процес щойно піднявся, власні заявки ще невідомі: пам'ятка й повідомлення однаково є (A7)")]
    [InlineData(ErrorCode.NotConnected)]
    [InlineData(ErrorCode.Internal)]
    public async Task FindTextAsync_WhenHostHasJustStarted(ErrorCode code)
    {
        DomainException exception = new(code, "ще не готово");
        InboxMessage reply = AgentSamples.BuildReply();
        _cli.Host.GetOwnClaimsAsync(CliFixture.Session, Arg.Any<CancellationToken>()).ThrowsAsync(exception);
        _cli.SetNewMessages(reply);

        string context = await ReadContextAsync();

        Assert.Contains($"{CliFixture.ProgramCall} inbox", context);
        Assert.Contains(UnreadWarning, context);
        Assert.Contains(AgentSamples.ReplyText, context);
    }

    [Fact(DisplayName = "Заявки не прочиталися вчасно: на повідомлення час лишається")]
    public async Task FindTextAsync_WhenReadingIsSlow()
    {
        InboxMessage reply = AgentSamples.BuildReply();
        _cli.SetTimeProvider(new ShortLimitTimeProvider(HookTimeLimits.ClaimReading));
        _cli.Host
            .GetActiveClaimsAsync(CliFixture.Session, Arg.Any<CancellationToken>())
            .Returns<IReadOnlyList<Claim>>(call => ReturnUnlessCancelled<Claim>(call.Arg<CancellationToken>()));
        _cli.Host
            .ReadNewMessagesAsync(CliFixture.Session, Arg.Any<CancellationToken>())
            .Returns<IReadOnlyList<InboxMessage>>(call => ReturnUnlessCancelled(call.Arg<CancellationToken>(), reply));

        string context = await ReadContextAsync();

        Assert.Contains(UnreadWarning, context);
        Assert.Contains(AgentSamples.ReplyText, context);
    }

    [Fact(DisplayName = "Проєкт не підключено: хук мовчить")]
    public async Task FindTextAsync_WhenProjectIsUnknown()
    {
        DomainException exception = new(ErrorCode.ProjectNotFound, "немає проєкту");
        _cli.Host.GetActiveClaimsAsync(CliFixture.Session, Arg.Any<CancellationToken>()).ThrowsAsync(exception);

        CommandResult result = await _cli.RunHookAsync("session-start", Input);

        Assert.Equal(ExitCodes.Success, result.ExitCode);
        Assert.Empty(result.Output);
    }

    [Fact(DisplayName = "Процес зник під час читання заявок: чат дізнається, що утиліта не працює (X39)")]
    public async Task FindTextAsync_WhenHostIsDown()
    {
        DomainException exception = new(ErrorCode.HostUnavailable, "процес зник");
        _cli.Host.GetActiveClaimsAsync(CliFixture.Session, Arg.Any<CancellationToken>()).ThrowsAsync(exception);

        string context = await ReadContextAsync();

        Assert.Contains("agentcomm не працює", context);
        Assert.DoesNotContain(UnreadWarning, context);
    }

    private static bool IsShown(string context, long claimId)
    {
        return context.Contains($"\nЗаявка {claimId};", StringComparison.Ordinal);
    }

    private static IReadOnlyList<T> ReturnUnlessCancelled<T>(CancellationToken cancellationToken, params IReadOnlyList<T> items)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return items;
    }

    private async ValueTask<string> ReadContextAsync()
    {
        CommandResult result = await _cli.RunHookAsync("session-start", Input);

        return HookOutputReader.ReadContext(result, "SessionStart") ?? string.Empty;
    }
}
