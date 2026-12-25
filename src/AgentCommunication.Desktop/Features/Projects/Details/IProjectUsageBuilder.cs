using AgentCommunication.Domain.Projects;

namespace AgentCommunication.Desktop.Features.Projects.Details;

/// <summary>Рахує витрату й стан проєкту для вікна.</summary>
internal interface IProjectUsageBuilder
{
    public ProjectUsage Build(ProjectSummary project);
}
