using AgentCommunication.Domain.Connection;

namespace AgentCommunication.Host.Features.Projects.Services;

/// <summary>Група людини, придатна для проєкту: порядок заявок тримається на id повідомлень супергрупи (X8).</summary>
internal interface ISupergroupReader
{
    public ValueTask<GroupSummary> GetSupergroupAsync(long groupId, CancellationToken cancellationToken);
}
