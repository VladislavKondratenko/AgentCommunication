using AgentCommunication.Protocol.Agents;

namespace AgentCommunication.Host.Features.Claims.Submit;

/// <summary>
/// Перечитує групу й знаходить перетини із заявками інших розробників та інших чатів того самого власника. Власні заявки
/// чату не рахуються: зону розширюють новою заявкою (X7).
/// </summary>
internal interface IOverlapReader
{
    /// <summary>
    /// Збій — «перетини невідомі», а не порожній список (A7) і не виняток: заявка вже в групі, і агент подав би її вдруге.
    /// </summary>
    public ValueTask<SubmitClaimResult> ReadOverlapsAsync(SentClaim claim, CancellationToken cancellationToken);
}
