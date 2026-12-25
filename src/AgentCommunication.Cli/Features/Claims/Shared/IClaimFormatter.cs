using AgentCommunication.Domain.Claims;

namespace AgentCommunication.Cli.Features.Claims.Shared;

/// <summary>Показує чужі заявки й перетини, відокремивши текст їхніх авторів (A5).</summary>
internal interface IClaimFormatter
{
    public string FormatClaim(Claim claim);
    public string FormatOverlap(ClaimOverlap overlap, long ownClaimId);
}
