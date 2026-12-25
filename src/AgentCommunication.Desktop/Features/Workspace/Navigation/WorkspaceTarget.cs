namespace AgentCommunication.Desktop.Features.Workspace.Navigation;

/// <summary>Куди перейти; RepositoryName є лише в сторінок проєкту.</summary>
internal sealed record class WorkspaceTarget
{
    public required WorkspacePageKind Kind { get; init; }
    public string? RepositoryName { get; init; }
}
