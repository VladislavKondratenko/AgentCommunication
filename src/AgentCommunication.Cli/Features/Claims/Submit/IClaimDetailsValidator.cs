using AgentCommunication.Domain.Claims;

namespace AgentCommunication.Cli.Features.Claims.Submit;

/// <summary>Перевіряє зміст заявки до звернення до фонового процесу; порушення — DomainException з InvalidInput.</summary>
internal interface IClaimDetailsValidator
{
    public void Validate(ClaimDetails details);
}
