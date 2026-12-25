using AgentCommunication.Domain.Connection;
using AgentCommunication.Host.Features.Projects.Storage;
using AgentCommunication.Protocol.Window;

namespace AgentCommunication.Host.Features.Projects.Services;

/// <summary>Чисті зміни списку проєктів за правилами пари «репозиторій — група»; порушення — DomainException.</summary>
internal interface IProjectListEditor
{
    public IReadOnlyList<ProjectSettings> AppendProject(IReadOnlyList<ProjectSettings> projects, ProjectSettings settings);
    public IReadOnlyList<ProjectSettings> ApplyChange(
        IReadOnlyList<ProjectSettings> projects, ProjectChange change, GroupSummary? group);
    public IReadOnlyList<ProjectSettings> ExpandLimitToday(IReadOnlyList<ProjectSettings> projects, string repositoryName);
    public IReadOnlyList<ProjectSettings> DropProject(IReadOnlyList<ProjectSettings> projects, string repositoryName);
    public ProjectSettings GetProject(IReadOnlyList<ProjectSettings> projects, string repositoryName);
}
