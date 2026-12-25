namespace AgentCommunication.Domain.Claims;

/// <summary>Текст заявки й закриття без позначки агента: її додає межа (A13).</summary>
public interface IClaimMessageFormatter
{
    public string FormatClaim(ClaimDetails details);
    public string FormatClosing(ClaimClosingKind kind);
}
