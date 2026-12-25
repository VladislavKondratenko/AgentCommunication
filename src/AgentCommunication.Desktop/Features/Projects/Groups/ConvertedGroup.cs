using AgentCommunication.Domain.Connection;

namespace AgentCommunication.Desktop.Features.Projects.Groups;

/// <summary>Звичайна група й супергрупа, на яку її перетворено.</summary>
internal sealed record class ConvertedGroup
{
    public required GroupSummary BasicGroup { get; init; }
    public required GroupSummary Supergroup { get; init; }
}
