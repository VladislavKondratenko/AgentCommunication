using NSubstitute;

namespace AgentCommunication.Host.Tests.Features.Projects.Mocks;

/// <summary>Керований годинник із місцевим поясом, відмінним від UTC: опівніч має бути місцевою.</summary>
internal sealed class LocalClock
{
    private const string ZoneName = "Test";
    private const int OffsetHours = 3;

    private static readonly TimeSpan Offset = TimeSpan.FromHours(OffsetHours);

    public LocalClock(DateTime localTime)
    {
        TimeZoneInfo zone = TimeZoneInfo.CreateCustomTimeZone(ZoneName, Offset, ZoneName, ZoneName);
        Provider = Substitute.For<TimeProvider>();
        Provider.LocalTimeZone.Returns(zone);
        SetLocalTime(localTime);
    }

    public TimeProvider Provider { get; }

    public void SetLocalTime(DateTime localTime)
    {
        DateTimeOffset now = new(localTime, Offset);
        Provider.GetUtcNow().Returns(now.ToUniversalTime());
    }
}
