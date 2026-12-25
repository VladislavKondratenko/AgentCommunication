namespace AgentCommunication.Host.Features.Projects.Storage;

/// <summary>Витрата ліміту за одну добу; для іншої дати вона вже не діє (X22).</summary>
internal sealed record class DailyUsage
{
    public required DateOnly Date { get; init; }
    public required int SentCount { get; init; }
    public required int ExtraCount { get; init; }
}
