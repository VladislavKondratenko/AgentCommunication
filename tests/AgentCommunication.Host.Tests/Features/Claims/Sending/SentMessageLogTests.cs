using AgentCommunication.Host.Features.Claims;
using AgentCommunication.Host.Features.Claims.Sending;
using AgentCommunication.Host.Features.Claims.Storage;
using AgentCommunication.Host.Tests.Features.Claims.Mocks;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Claims.Sending;

public sealed class SentMessageLogTests : IDisposable
{
    private const long QuestionId = 7;
    private const long NextId = 8;

    private readonly HostSandbox _sandbox = new();
    private readonly CancellationToken _token = CancellationToken.None;

    [Fact(DisplayName = "Запитання й відповідь на нього не записалися: наступний запис зберігає один запис, уже з відповіддю")]
    public async Task SetAnswered_WhenQuestionIsNotWritten()
    {
        SentMessage question = BuildQuestion(FakeGroup.GroupId);
        SentMessage answered = question with { IsAnswered = true };
        SentMessage next = question with { MessageId = NextId };
        SentMessage[] expected = [answered, next];
        string obstacle = _sandbox.CreateWriteObstacle(SentMessagesState.FileName);
        ISentMessageLog log = GetLog();
        await Assert.ThrowsAnyAsync<Exception>(() => log.AddAsync(question, _token).AsTask());
        await Assert.ThrowsAnyAsync<Exception>(() => log.SetAnsweredAsync(question, _token).AsTask());
        Directory.Delete(obstacle);

        await log.AddAsync(next, _token);
        _sandbox.ReopenServices();
        IReadOnlyList<SentMessage> saved = GetSaved();

        Assert.Equal(expected, saved);
    }

    [Fact(DisplayName = "Однаковий id у двох групах — різні запитання: відповідь закриває лише своє")]
    public async Task SetAnswered_WhenIdIsSharedByGroups()
    {
        long[] expectedIds = [QuestionId];
        SentMessage question = BuildQuestion(FakeGroup.GroupId);
        SentMessage other = BuildQuestion(FakeGroup.OtherGroupId);
        await GetLog().AddAsync(question, _token);
        await GetLog().AddAsync(other, _token);

        await GetLog().SetAnsweredAsync(question, _token);
        _sandbox.ReopenServices();
        IReadOnlyList<SentMessage> open = GetLog().FindOpenQuestions();
        IReadOnlySet<long> answeredIds = GetLog().FindAnsweredQuestionIds(FakeGroup.GroupId);
        IReadOnlySet<long> otherAnsweredIds = GetLog().FindAnsweredQuestionIds(FakeGroup.OtherGroupId);

        Assert.Equal([other], open);
        Assert.Equal(expectedIds, answeredIds);
        Assert.Empty(otherAnsweredIds);
    }

    public void Dispose()
    {
        _sandbox.Dispose();
    }

    private static SentMessage BuildQuestion(long groupId)
    {
        AgentChat chat = new() { SessionId = "chat", GroupId = groupId };
        return new()
        {
            Chat = chat,
            MessageId = QuestionId,
            Kind = SentMessageKind.Reply,
            SentAt = DateTimeOffset.UnixEpoch,
            IsQuestion = true,
        };
    }

    private ISentMessageLog GetLog()
    {
        return _sandbox.GetService<ISentMessageLog>();
    }

    private IReadOnlyList<SentMessage> GetSaved()
    {
        return _sandbox.GetService<IStateStore<SentMessagesState>>().GetState().Messages;
    }
}
