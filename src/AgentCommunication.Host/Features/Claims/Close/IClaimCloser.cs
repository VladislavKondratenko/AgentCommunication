namespace AgentCommunication.Host.Features.Claims.Close;

/// <summary>Закриває активну заявку цього власника, хоч який його чат її подав.</summary>
internal interface IClaimCloser
{
    public ValueTask CloseAsync(ClaimClosing closing, CancellationToken cancellationToken);
}
