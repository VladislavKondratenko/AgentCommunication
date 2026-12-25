namespace AgentCommunication.Host.Features.Projects.Storage;

/// <summary>Пошук і заміна в списку проєктів. Назви репозиторіїв GitHub не розрізняють регістру.</summary>
internal static class ProjectListExtensions
{
    public static ProjectSettings? FindByRepository(this IReadOnlyList<ProjectSettings> projects, string repositoryName)
    {
        return projects.SingleOrDefault(x => x.HasRepository(repositoryName));
    }

    public static ProjectSettings? FindByGroup(this IReadOnlyList<ProjectSettings> projects, long groupId)
    {
        return projects.SingleOrDefault(x => x.GroupId == groupId);
    }

    public static IReadOnlyList<ProjectSettings> ReplaceProject(
        this IReadOnlyList<ProjectSettings> projects, ProjectSettings changed)
    {
        return [.. projects.Select(x => x.HasRepository(changed.RepositoryName) ? changed : x)];
    }

    private static bool HasRepository(this ProjectSettings project, string repositoryName)
    {
        return string.Equals(project.RepositoryName, repositoryName, StringComparison.OrdinalIgnoreCase);
    }
}
