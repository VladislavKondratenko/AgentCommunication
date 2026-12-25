using AgentCommunication.Domain.Messages;

namespace AgentCommunication.Domain.Claims;

internal sealed class ClaimHistoryReader : IClaimHistoryReader
{
    // Припущення X7: стільки без відповідей заявка вважається забутою.
    private static readonly TimeSpan StaleAfter = TimeSpan.FromHours(24);

    private readonly IClaimMessageParser _parser;

    public ClaimHistoryReader(IClaimMessageParser parser)
    {
        _parser = parser;
    }

    public IReadOnlyList<Claim> Read(IReadOnlyList<GroupMessage> history, DateTimeOffset now)
    {
        List<GroupMessage> messages = [.. history.GroupBy(x => x.Id).Select(FindLatestVersion).OrderBy(x => x.Id)];
        ILookup<long?, GroupMessage> repliesByTarget = messages.ToLookup(x => x.ReplyToId);

        List<Claim> claims = [];
        foreach (GroupMessage message in messages)
        {
            ClaimDetails? details = _parser.ParseClaim(message.Text);
            if (details is null)
            {
                continue;
            }

            IReadOnlyList<GroupMessage> replies = [.. repliesByTarget[message.Id]];
            Claim claim = BuildClaim(message, details, replies);
            Claim datedClaim = claim with { IsStale = IsStale(claim, replies, now) };
            claims.Add(datedClaim);
        }

        return claims;
    }

    // Те саме повідомлення може прийти і з історії, і з оновлень: чинна остання редакція, а текст лише розв'язує нічию.
    private static GroupMessage FindLatestVersion(IEnumerable<GroupMessage> versions)
    {
        return versions.OrderBy(x => x.EditedAt).ThenBy(x => x.Text, StringComparer.Ordinal).Last();
    }

    private static bool IsStale(Claim claim, IReadOnlyList<GroupMessage> replies, DateTimeOffset now)
    {
        DateTimeOffset lastActivity = replies.Select(x => x.SentAt).Append(claim.SentAt).Max();

        return claim.Status is ClaimStatus.Active && now - lastActivity >= StaleAfter;
    }

    private Claim BuildClaim(GroupMessage message, ClaimDetails details, IReadOnlyList<GroupMessage> replies)
    {
        IEnumerable<GroupMessage> ownReplies = replies.Where(x => x.AuthorId == message.AuthorId);

        return new()
        {
            Id = message.Id,
            AuthorId = message.AuthorId,
            AuthorName = message.AuthorName,
            Details = details,
            Status = FindStatus(ownReplies),
            SentAt = message.SentAt,
            IsEdited = message.EditedAt is not null,
        };
    }

    private ClaimStatus FindStatus(IEnumerable<GroupMessage> ownReplies)
    {
        ClaimClosingKind closing = ownReplies
            .OrderBy(x => x.Id)
            .Select(x => _parser.ParseClosing(x.Text))
            .FirstOrDefault(x => x is not ClaimClosingKind.None);

        return closing switch
        {
            ClaimClosingKind.Done => ClaimStatus.Done,
            ClaimClosingKind.Withdrawn => ClaimStatus.Withdrawn,
            _ => ClaimStatus.Active,
        };
    }
}
