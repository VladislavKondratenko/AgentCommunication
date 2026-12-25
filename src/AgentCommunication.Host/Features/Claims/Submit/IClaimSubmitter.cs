using AgentCommunication.Domain.Claims;
using AgentCommunication.Protocol.Agents;

namespace AgentCommunication.Host.Features.Claims.Submit;

/// <summary>Надсилає заявку й повідомляє про перетини; надсилання не залежить від них (X29).</summary>
internal interface IClaimSubmitter
{
    public ValueTask<SubmitClaimResult> SubmitAsync(
        AgentChat chat, ClaimDetails details, CancellationToken cancellationToken);
}
