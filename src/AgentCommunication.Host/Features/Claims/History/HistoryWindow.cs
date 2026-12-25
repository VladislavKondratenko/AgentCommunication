namespace AgentCommunication.Host.Features.Claims.History;

/// <summary>Скільки історії групи бере до уваги утиліта (X25).</summary>
internal static class HistoryWindow
{
    public static readonly TimeSpan Length = TimeSpan.FromDays(30);
}
