namespace AgentCommunication.Protocol.Window;

/// <summary>Нова пара «репозиторій — група».</summary>
public sealed record class NewProject
{
    public required string Folder { get; init; }
    public required long GroupId { get; init; }
    public bool AreHooksInstalled { get; init; }
}
