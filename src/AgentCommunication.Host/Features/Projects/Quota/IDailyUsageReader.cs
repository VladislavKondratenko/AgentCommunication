using AgentCommunication.Host.Features.Projects.Storage;

namespace AgentCommunication.Host.Features.Projects.Quota;

/// <summary>Витрата за сьогодні: опівночі за місцевим часом вона починається з нуля (X22).</summary>
internal interface IDailyUsageReader
{
    public DailyUsage GetUsageToday(ProjectSettings project);
}
