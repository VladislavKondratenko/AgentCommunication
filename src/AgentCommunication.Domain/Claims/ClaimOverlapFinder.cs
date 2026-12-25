using AgentCommunication.Domain.Messages;

namespace AgentCommunication.Domain.Claims;

internal sealed class ClaimOverlapFinder : IClaimOverlapFinder
{
    public IReadOnlyList<ClaimOverlap> Find(ClaimDetails details, IReadOnlyList<Claim> activeClaims)
    {
        return
        [
            .. activeClaims
                .Where(x => x.Status is ClaimStatus.Active)
                .OrderBy(x => x.Id)
                .Select(claim => BuildOverlap(details, claim))
                .Where(x => x.Kinds.Count > 0),
        ];
    }

    private static ClaimOverlap BuildOverlap(ClaimDetails own, Claim other)
    {
        IReadOnlyList<string> paths = FindSharedPaths(own.Zone, other.Details.Zone);
        IReadOnlyList<string> contracts = FindSharedItems(own.Contracts, other.Details.Contracts);
        IReadOnlyList<string> decisions = FindSharedItems(own.Decisions, other.Details.Decisions);
        IReadOnlyList<string> roadmapItems = FindSharedItems(own.RoadmapItems, other.Details.RoadmapItems);

        List<(OverlapKind Kind, IReadOnlyList<string> Items)> candidates =
        [
            (OverlapKind.File, paths),
            (OverlapKind.Contract, contracts),
            (OverlapKind.Decision, decisions),
            (OverlapKind.RoadmapItem, roadmapItems),
        ];
        List<OverlapKind> kinds = [.. candidates.Where(x => x.Items.Count > 0).Select(x => x.Kind)];

        return new()
        {
            Other = other,
            Kinds = kinds,
            SharedItems = [.. candidates.SelectMany(x => x.Items)],
        };
    }

    private static IReadOnlyList<string> FindSharedPaths(IReadOnlyList<string> ownZone, IReadOnlyList<string> otherZone)
    {
        IReadOnlyList<string> ownPaths = RepositoryPath.NormalizeAll(ownZone);
        IReadOnlyList<string> otherPaths = RepositoryPath.NormalizeAll(otherZone);

        // Спільне в теки й вкладеного шляху — вужчий із двох.
        IEnumerable<string> ownNested = ownPaths.Where(own => otherPaths.Any(x => RepositoryPath.IsCovering(x, own)));
        IEnumerable<string> otherNested = otherPaths.Where(other => ownPaths.Any(x => RepositoryPath.IsCovering(x, other)));

        return [.. ownNested.Union(otherNested, StringComparer.OrdinalIgnoreCase)];
    }

    private static IReadOnlyList<string> FindSharedItems(IReadOnlyList<string> ownItems, IReadOnlyList<string> otherItems)
    {
        IReadOnlyList<string> otherValues = SingleLineText.NormalizeItems(otherItems);

        return [.. SingleLineText.NormalizeItems(ownItems).Intersect(otherValues, StringComparer.OrdinalIgnoreCase)];
    }
}
