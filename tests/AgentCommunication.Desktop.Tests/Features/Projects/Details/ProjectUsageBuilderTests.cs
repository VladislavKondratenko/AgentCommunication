using AgentCommunication.Desktop.Features.Projects.Details;
using AgentCommunication.Desktop.Tests.Mocks;
using AgentCommunication.Domain.Projects;
using Xunit;

namespace AgentCommunication.Desktop.Tests.Features.Projects.Details;

public sealed class ProjectUsageBuilderTests
{
    private readonly ProjectUsageBuilder _builder = new();

    [Theory(DisplayName = "Стан проєкту: працює, майже ліміт із 90 %, ліміт вичерпано")]
    [InlineData(44, (int)ProjectUsageState.Working, 6)]
    [InlineData(45, (int)ProjectUsageState.NearLimit, 5)]
    [InlineData(50, (int)ProjectUsageState.LimitReached, 0)]
    [InlineData(51, (int)ProjectUsageState.LimitReached, 0)]
    public void Build_FindsState(int sentToday, int expectedState, int expectedLeft)
    {
        ProjectSummary project = Samples.Projects[0] with { SentToday = sentToday };

        ProjectUsage usage = _builder.Build(project);

        Assert.Equal((ProjectUsageState)expectedState, usage.State);
        Assert.Equal(expectedLeft, usage.LeftCount);
    }

    [Fact(DisplayName = "Додане на сьогодні збільшує доступну кількість")]
    public void Build_AddsExtraToCapacity()
    {
        const int limitWithExtra = 60;
        ProjectSummary project = Samples.Projects[0] with { SentToday = 50, ExtraToday = 10 };

        ProjectUsage usage = _builder.Build(project);

        Assert.Equal(limitWithExtra, usage.Capacity);
        Assert.Equal(ProjectUsageState.Working, usage.State);
    }

    [Fact(DisplayName = "Пауза важливіша за ліміт, але шкала й далі попереджає про ліміт")]
    public void Build_WhenPausedAtLimit()
    {
        ProjectSummary project = Samples.Projects[0] with { SentToday = 50, IsPaused = true };

        ProjectUsage usage = _builder.Build(project);

        Assert.Equal(ProjectUsageState.Paused, usage.State);
        Assert.True(usage.IsNearLimit);
    }
}
