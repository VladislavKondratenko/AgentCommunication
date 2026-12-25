namespace AgentCommunication.Protocol.Updates;

/// <summary>Вміст файлу про нову версію.</summary>
internal sealed record class VersionNewsRecord
{
    /// <summary>Для якої встановленої версії це новина: після оновлення запис перестає діяти сам.</summary>
    public required string InstalledVersion { get; init; }

    public string? NewVersion { get; init; }
}
