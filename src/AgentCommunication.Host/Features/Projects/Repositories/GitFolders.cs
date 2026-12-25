namespace AgentCommunication.Host.Features.Projects.Repositories;

/// <summary>Службові теки git: у worktree вони різні, у звичайному клоні й підмодулі — та сама тека.</summary>
internal sealed record class GitFolders
{
    /// <summary>Корінь робочої копії, для якої знайдено теки.</summary>
    public required string Root { get; init; }

    /// <summary>Своя для кожного worktree: тут лежить index.</summary>
    public required string Worktree { get; init; }

    /// <summary>Спільна для всіх worktree: config та info/exclude.</summary>
    public required string Common { get; init; }
}
