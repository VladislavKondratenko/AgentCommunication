using AgentCommunication.Domain.Connection;

namespace AgentCommunication.Desktop.Features.Projects.Groups;

/// <summary>Готує список груп: схожа на репозиторій — перша, решта за назвою.</summary>
internal interface IGroupRowBuilder
{
    public IReadOnlyList<GroupRow> Build(IReadOnlyList<GroupSummary> groups, string repositoryTitle);
}
