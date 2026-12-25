using AgentCommunication.Domain.Claims;

namespace AgentCommunication.Host.Features.Claims.History;

/// <summary>Активні заявки групи з її історії.</summary>
internal interface IClaimCatalog
{
    /// <summary>
    /// Активні заявки, подані саме цим чатом: з пам'яті, без мережі й очікування. Історію ще не прочитано — помилка
    /// NotConnected: порожній список означає «заявки немає».
    /// </summary>
    public IReadOnlyList<Claim> GetOwnClaims(AgentChat chat);
    public ValueTask<IReadOnlyList<Claim>> GetActiveClaimsAsync(long groupId, CancellationToken cancellationToken);

    /// <summary>Перечитує групу: лише так видно заявки, подані щойно (A7).</summary>
    public ValueTask<IReadOnlyList<Claim>> FetchActiveClaimsAsync(long groupId, CancellationToken cancellationToken);
}
