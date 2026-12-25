using AgentCommunication.Domain.Claims;
using AgentCommunication.Domain.Tests.Mocks;
using Xunit;

namespace AgentCommunication.Domain.Tests.Claims;

public sealed class ClaimOverlapFinderTests
{
    private const long OtherId = 10;
    private const long LaterId = 11;
    private const string SharedZone = "src/Foo";

    private readonly ClaimOverlapFinder _finder = new();

    [Theory(DisplayName = "Спільні файли — перетин; спільним є вужчий шлях")]
    [InlineData("src/Foo", "src/Foo", "src/Foo")]
    [InlineData("src", "src/Foo/A.cs", "src/Foo/A.cs")]
    [InlineData("src/Foo/A.cs", "src", "src/Foo/A.cs")]
    [InlineData("SRC\\foo\\", "src/Foo", "SRC/foo")]
    [InlineData(".", "web", "web")]
    public void Find_WhenZonesOverlap(string ownZone, string otherZone, string expectedItem)
    {
        ClaimDetails own = ClaimFactory.BuildDetails(ownZone);
        Claim other = ClaimFactory.BuildClaim(OtherId, ClaimFactory.BuildDetails(otherZone));

        IReadOnlyList<ClaimOverlap> overlaps = _finder.Find(own, [other]);
        ClaimOverlap overlap = Assert.Single(overlaps);
        OverlapKind kind = Assert.Single(overlap.Kinds);
        string item = Assert.Single(overlap.SharedItems);

        Assert.Equal(OverlapKind.File, kind);
        Assert.Equal(expectedItem, item);
    }

    [Theory(DisplayName = "Різні теки не перетинаються, навіть коли назва однієї починається з іншої")]
    [InlineData("src/Foo", "src/FooBar")]
    [InlineData("src/FooBar", "src/Foo")]
    [InlineData("../src", "src")]
    public void Find_WhenZonesAreSeparate(string ownZone, string otherZone)
    {
        ClaimDetails own = ClaimFactory.BuildDetails(ownZone);
        Claim other = ClaimFactory.BuildClaim(OtherId, ClaimFactory.BuildDetails(otherZone));

        IReadOnlyList<ClaimOverlap> overlaps = _finder.Find(own, [other]);

        Assert.Empty(overlaps);
    }

    [Theory(DisplayName = "Спільний контракт, рішення чи пункт ROADMAP — перетин")]
    [InlineData(OverlapKind.Contract)]
    [InlineData(OverlapKind.Decision)]
    [InlineData(OverlapKind.RoadmapItem)]
    public void Find_WhenItemIsShared(OverlapKind kind)
    {
        ClaimDetails own = BuildDetailsWithItem("src/Own", kind, "Api  V1");
        ClaimDetails otherDetails = BuildDetailsWithItem("src/Other", kind, "API v1");
        Claim other = ClaimFactory.BuildClaim(OtherId, otherDetails);

        IReadOnlyList<ClaimOverlap> overlaps = _finder.Find(own, [other]);
        ClaimOverlap overlap = Assert.Single(overlaps);
        OverlapKind foundKind = Assert.Single(overlap.Kinds);

        Assert.Equal(kind, foundKind);
    }

    [Fact(DisplayName = "Закриті заявки не враховано, решта впорядкована за id")]
    public void Find_WhenClaimsAreMixed()
    {
        const long ClosedId = 9;
        ClaimDetails details = ClaimFactory.BuildDetails(SharedZone);
        Claim closed = ClaimFactory.BuildClaim(ClosedId, details) with { Status = ClaimStatus.Done };
        Claim earlier = ClaimFactory.BuildClaim(OtherId, details);
        Claim later = ClaimFactory.BuildClaim(LaterId, details);
        long[] expectedIds = [OtherId, LaterId];

        IReadOnlyList<ClaimOverlap> overlaps = _finder.Find(details, [later, closed, earlier]);
        IEnumerable<long> ids = overlaps.Select(x => x.Other.Id);

        Assert.Equal(expectedIds, ids);
    }

    [Fact(DisplayName = "Усі види спільного з однією заявкою зібрано в один перетин")]
    public void Find_WhenSeveralKindsAreShared()
    {
        const string Contract = "API";
        ClaimDetails details = BuildDetailsWithItem(SharedZone, OverlapKind.Contract, Contract);
        Claim other = ClaimFactory.BuildClaim(OtherId, details);
        OverlapKind[] expectedKinds = [OverlapKind.File, OverlapKind.Contract];
        string[] expectedItems = [SharedZone, Contract];

        IReadOnlyList<ClaimOverlap> overlaps = _finder.Find(details, [other]);
        ClaimOverlap overlap = Assert.Single(overlaps);

        Assert.Equal(expectedKinds, overlap.Kinds);
        Assert.Equal(expectedItems, overlap.SharedItems);
    }

    private static ClaimDetails BuildDetailsWithItem(string zone, OverlapKind kind, string item)
    {
        ClaimDetails details = ClaimFactory.BuildDetails(zone);

        return kind switch
        {
            OverlapKind.Contract => details with { Contracts = [item] },
            OverlapKind.Decision => details with { Decisions = [item] },
            OverlapKind.RoadmapItem => details with { RoadmapItems = [item] },
            _ => details,
        };
    }
}
