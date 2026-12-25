using AgentCommunication.Cli.Features.Shared.Claims;
using AgentCommunication.Cli.Features.Shared.Guidance;
using AgentCommunication.Cli.Resources;
using AgentCommunication.Domain.Claims;
using AgentCommunication.Domain.Errors;
using AgentCommunication.Protocol.Agents;

namespace AgentCommunication.Cli.Features.Hooks.SessionStart;

internal sealed class ForeignClaimsReader : IForeignClaimsReader
{
    public const int MaximumClaims = 15;

    // Понад 10 000 символів разом Claude Code ховає вивід хука у файл, а в ньому ще пам'ятка й повідомлення:
    // https://code.claude.com/docs/en/hooks.
    public const int MaximumLength = 3000;

    private const char LineBreak = '\n';

    private readonly IAgentHost _host;
    private readonly IClaimFormatter _formatter;
    private readonly ICommandGuide _guide;
    private readonly TimeProvider _timeProvider;

    public ForeignClaimsReader(
        IAgentHost host, IClaimFormatter formatter, ICommandGuide guide, TimeProvider timeProvider)
    {
        _host = host;
        _formatter = formatter;
        _guide = guide;
        _timeProvider = timeProvider;
    }

    public async ValueTask<string?> FindTextAsync(AgentSession session, CancellationToken cancellationToken)
    {
        using CancellationTokenSource deadline = new(HookTimeLimits.ClaimReadingDeadline, _timeProvider);
        try
        {
            // Перший запит може піднімати фоновий процес, а це довше за межу читання: інакше замість причини, чому
            // процес не запустився, агент побачив би лише «не відповіла вчасно».
            await LaunchHostAsync(session, cancellationToken);

            using CancellationTokenSource timeLimit = new(HookTimeLimits.ClaimReading, _timeProvider);
            using CancellationTokenSource linked =
                CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, deadline.Token, timeLimit.Token);
            return await FindTextCoreAsync(session, linked.Token);
        }
        catch (Exception exception) when (cancellationToken.IsCancellationRequested is false && IsTolerated(exception))
        {
            // «Не прочитано» — не те саме, що «немає» (A7).
            string listLine = _guide.BuildListLine(session.SessionId);
            return Texts.Format(Texts.ForeignClaimsUnread, listLine);
        }
    }

    private async ValueTask LaunchHostAsync(AgentSession session, CancellationToken cancellationToken)
    {
        try
        {
            await _host.GetOwnClaimsAsync(session, cancellationToken);
        }
        catch (DomainException exception) when (exception.Code is ErrorCode.NotConnected)
        {
            // Процес щойно піднявся й ще не з'єднався; чинні заявки цього з'єднання дочекаються.
        }
    }

    private async ValueTask<string?> FindTextCoreAsync(AgentSession session, CancellationToken cancellationToken)
    {
        IReadOnlyList<Claim> active = await _host.GetActiveClaimsAsync(session, cancellationToken);
        // Власні заявки процес знає лише після завантаження історії, тож вони читаються після чинних.
        IReadOnlyList<Claim> own = await _host.GetOwnClaimsAsync(session, cancellationToken);
        HashSet<long> ownIds = [.. own.Select(x => x.Id)];
        IReadOnlyList<Claim> foreign = [.. active.Where(x => ownIds.Contains(x.Id) is false).OrderBy(x => x.Id)];

        return foreign.Count == 0 ? null : FormatClaims(foreign, session.SessionId);
    }

    private string FormatClaims(IReadOnlyList<Claim> claims, string sessionId)
    {
        IReadOnlyList<string> newest = FormatNewest(claims);
        List<string> parts = [Texts.ForeignClaimsIntroduction, .. newest];
        if (claims.Count > newest.Count)
        {
            string listLine = _guide.BuildListLine(sessionId);
            string remainder = Texts.Format(Texts.ForeignClaimsMore, claims.Count - newest.Count, listLine);
            parts.Add(remainder);
        }

        return string.Join(LineBreak, parts);
    }

    private IReadOnlyList<string> FormatNewest(IReadOnlyList<Claim> claims)
    {
        List<string> newest = [];
        int length = 0;
        foreach (string text in claims.TakeLast(MaximumClaims).Reverse().Select(_formatter.FormatClaim))
        {
            length += text.Length;
            if (length > MaximumLength)
            {
                break;
            }

            newest.Insert(0, text);
        }

        return newest;
    }

    private static bool IsTolerated(Exception exception)
    {
        return exception is not DomainException { Code: ErrorCode.ProjectNotFound or ErrorCode.HostUnavailable };
    }
}
