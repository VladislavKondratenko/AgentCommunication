using AgentCommunication.Domain;
using AgentCommunication.Domain.Messages;
using AgentCommunication.Host.Features.Delivery.Unanswered;
using AgentCommunication.Host.Tests.Features.Claims.Mocks;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Delivery.Unanswered;

public sealed class TaskAnswerFinderTests : IDisposable
{
    private const string TaskText = "#task Полагодити вхід";
    private const string AnswerText = "🤖 Беру";

    private readonly ServiceProvider _services;
    private readonly FakeGroup _group = new(TimeProvider.System);
    private readonly TaskAnswerFinder _finder;

    public TaskAnswerFinderTests()
    {
        ServiceCollection services = new();
        _services = services.AddDomain().BuildServiceProvider();
        ITaskMessageParser parser = _services.GetRequiredService<ITaskMessageParser>();
        _finder = new(parser);
    }

    public void Dispose()
    {
        _services.Dispose();
    }

    [Theory(DisplayName = "Відповідь на уточнення автора — відповідь і на задачу; відповідь на його нову задачу — ні")]
    [InlineData("Лише для телефона", true)]
    [InlineData("#task Ще одна", false)]
    public void HasAnswer_WhenAuthorContinuesTopic(string continuation, bool expected)
    {
        GroupMessage task = _group.AddMessage(FakeGroup.OwnerId, TaskText);
        GroupMessage next = _group.AddReply(FakeGroup.OwnerId, continuation, task.Id);
        GroupMessage answer = _group.AddReply(FakeGroup.OwnerId, AnswerText, next.Id);

        bool hasAnswer = _finder.HasAnswer(task, [task, next, answer]);

        Assert.Equal(expected, hasAnswer);
    }

    [Theory(DisplayName = "Відповідь на інше зображення того самого альбому — відповідь на задачу в підписі")]
    [InlineData(1, true)]
    [InlineData(2, false)]
    public void HasAnswer_WhenAlbumItemIsAnswered(long answeredAlbumId, bool expected)
    {
        const long albumId = 1;
        GroupMessage task = _group.AddAlbumImage(FakeGroup.OwnerId, TaskText, albumId);
        GroupMessage item = _group.AddAlbumImage(FakeGroup.OwnerId, string.Empty, answeredAlbumId);
        GroupMessage answer = _group.AddReply(FakeGroup.ColleagueId, AnswerText, item.Id);

        bool hasAnswer = _finder.HasAnswer(task, [task, item, answer]);

        Assert.Equal(expected, hasAnswer);
    }
}
