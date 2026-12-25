using AgentCommunication.Protocol.Channel;
using AgentCommunication.Protocol.Updates;
using Microsoft.Extensions.Time.Testing;
using Xunit;

namespace AgentCommunication.Protocol.Tests.Updates;

public sealed class UpdateMarkTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), $"agentcomm-{Guid.NewGuid():N}");
    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 12, 25, 10, 0, 0, TimeSpan.Zero));
    private readonly UpdateMark _mark;

    public UpdateMarkTests()
    {
        ChannelOptions options = ChannelOptionsBuilder.Build(_folder, hostPath: null);
        _mark = new(options, _time);
    }

    [Fact(DisplayName = "Позначки немає, навіть теки даних немає — оновлення не йде, прибирання не заважає")]
    public void IsActive_WhenNeverSet()
    {
        _mark.Clear();

        Assert.False(_mark.IsActive);
    }

    [Theory(DisplayName = "Позначка діє лише хвилину: невдале оновлення не лишає агентів без зв'язку")]
    [InlineData(0, true)]
    [InlineData(59, true)]
    [InlineData(60, false)]
    public void IsActive_DependsOnAge(int seconds, bool expected)
    {
        _mark.Set();
        _time.Advance(TimeSpan.FromSeconds(seconds));

        Assert.Equal(expected, _mark.IsActive);
    }

    [Fact(DisplayName = "Нова версія запустилася й прибрала позначку — фоновий процес можна запускати")]
    public void Clear_WhenSet()
    {
        _mark.Set();

        _mark.Clear();

        Assert.False(_mark.IsActive);
    }

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }
}
