using AgentCommunication.Domain.Messages;

namespace AgentCommunication.Domain.Claims;

/// <summary>Текст заявки й закриття без позначки агента: її додає межа (A13).</summary>
public interface IClaimMessageFormatter
{
    public StyledText FormatClaim(ClaimDetails details);
    public StyledText FormatClosing(ClaimClosingKind kind);
}
