namespace AgentCommunication.Domain.Claims;

/// <summary>Розбирає текст групи за форматом X7; будь-який чужий текст — не помилка, а «не заявка».</summary>
public interface IClaimMessageParser
{
    public ClaimDetails? ParseClaim(string text);
    public ClaimClosingKind ParseClosing(string text);
}
