namespace AgentCommunication.Host.Features.Delivery.Sync;

/// <summary>Пауза між повторами після збою: зростає, щоб тривалий збій не навантажував ні Telegram, ні журнал.</summary>
internal static class RetryPause
{
    private const int GrowthFactor = 2;

    public static readonly TimeSpan First = TimeSpan.FromSeconds(5);
    public static readonly TimeSpan Longest = TimeSpan.FromMinutes(5);

    /// <summary>Попередня <c>null</c> — це перший збій поспіль.</summary>
    public static TimeSpan ComputeNext(TimeSpan? previous)
    {
        if (previous is not TimeSpan pause)
        {
            return First;
        }

        TimeSpan longer = pause * GrowthFactor;
        return longer < Longest ? longer : Longest;
    }
}
