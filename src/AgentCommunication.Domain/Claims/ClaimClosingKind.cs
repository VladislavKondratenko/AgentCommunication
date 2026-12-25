namespace AgentCommunication.Domain.Claims;

/// <summary>Як закрито заявку: «Готово» або «Знято» (X7).</summary>
public enum ClaimClosingKind
{
    None = 0,
    Done = 1,
    Withdrawn = 2,
}
