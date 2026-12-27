using AgentCommunication.Domain.Messages;
using AgentCommunication.Host.Features.Delivery.Unanswered;
using AgentCommunication.Host.Tests.Features.Claims.Mocks;
using AgentCommunication.Host.Tests.Features.Delivery.Mocks;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Delivery.Unanswered;

public sealed class UnansweredTaskReaderTests : IDisposable
{
    private const string TaskText = "#task Полагодити вхід";

    private readonly HostSandbox _sandbox = new();
    private readonly CancellationToken _token = CancellationToken.None;

    public void Dispose()
    {
        _sandbox.Dispose();
    }

    [Theory(DisplayName = "Порядок задач — за групою, потім за Id, хоч би як стояли проєкти")]
    [InlineData(FakeGroup.GroupId, FakeGroup.OtherGroupId)]
    [InlineData(FakeGroup.OtherGroupId, FakeGroup.GroupId)]
    public async Task GetTasks_WhenProjectOrderDiffers(long firstGroupId, long secondGroupId)
    {
        _sandbox.SetProjects(firstGroupId, secondGroupId);
        await _sandbox.ReadMissedAsync(_token);
        GroupMessage first = _sandbox.Group.AddMessage(FakeGroup.OwnerId, TaskText);
        GroupMessage second = _sandbox.Group.AddMessage(FakeGroup.OwnerId, TaskText);
        GroupMessage other = _sandbox.Group.AddToOtherGroup(FakeGroup.OwnerId, TaskText);
        await _sandbox.PublishAsync(second);
        await _sandbox.PublishAsync(first);
        await _sandbox.PublishAsync(other);

        IReadOnlyList<GroupMessage> tasks = await _sandbox.GetService<IUnansweredTaskReader>().GetTasksAsync(_token);

        Assert.Equal([other, first, second], tasks);
    }
}
