using AgentCommunication.Domain.Claims;

namespace AgentCommunication.Domain.Tests.Mocks;

internal static class ClaimFactory
{
    private const long AuthorId = 501;

    private static readonly DateTimeOffset SentAt = new(2026, 1, 15, 12, 0, 0, TimeSpan.Zero);

    public static ClaimDetails BuildDetails(params string[] zone)
    {
        return new()
        {
            Summary = "вихід учасника",
            Zone = zone,
            Branch = "feature/leave",
        };
    }

    public static Claim BuildClaim(long id, ClaimDetails details)
    {
        return new()
        {
            Id = id,
            AuthorId = AuthorId,
            AuthorName = "Автор",
            Details = details,
            Status = ClaimStatus.Active,
            SentAt = SentAt,
        };
    }
}
