using AgentCommunication.Domain.Connection;

namespace AgentCommunication.Telegram;

/// <summary>Список груп людини; єдиний виняток із білого списку, лише для вікна (A13).</summary>
public interface IGroupDirectory
{
    public ValueTask<IReadOnlyList<GroupSummary>> GetGroupsAsync(CancellationToken cancellationToken);
}
