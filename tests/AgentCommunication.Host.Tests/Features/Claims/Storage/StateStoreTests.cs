using AgentCommunication.Domain.Errors;
using AgentCommunication.Host.Features.Claims.Sending;
using AgentCommunication.Host.Features.Claims.Storage;
using AgentCommunication.Host.Tests.Features.Claims.Mocks;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Claims.Storage;

public sealed class StateStoreTests : IDisposable
{
    private const long MessageId = 7;

    private readonly HostSandbox _sandbox = new();

    [Fact(DisplayName = "Записаний стан читається після перезапуску, тимчасового файла не лишається")]
    public async Task Update_WhenRestarted()
    {
        SentMessagesState expected = BuildState();
        await GetStore().UpdateAsync(_ => expected, CancellationToken.None);

        _sandbox.ReopenServices();
        SentMessagesState restored = GetStore().GetState();

        string[] files = Directory.GetFiles(_sandbox.DataFolder);
        Assert.Equal(expected.Messages, restored.Messages);
        Assert.Single(files);
    }

    [Fact(DisplayName = "Пошкоджений файл — помилка, а не порожній стан, і файл лишається недоторканим")]
    public async Task Update_WhenFileIsBroken()
    {
        const string brokenContent = "{ broken";
        string path = Path.Combine(_sandbox.DataFolder, SentMessagesState.FileName);
        await File.WriteAllTextAsync(path, brokenContent);

        DomainException exception = await Assert.ThrowsAsync<DomainException>(
            () => GetStore().UpdateAsync(_ => BuildState(), CancellationToken.None).AsTask());

        string content = await File.ReadAllTextAsync(path);
        Assert.Equal(ErrorCode.Internal, exception.Code);
        Assert.Equal(brokenContent, content);
    }

    [Fact(DisplayName = "Стан, записаний до появи підтверджень і запитань, читається як звичайні повідомлення")]
    public async Task Get_WhenNewFieldsAreAbsent()
    {
        const string content = """
            {"Messages":[{"Chat":{"SessionId":"chat","GroupId":1},"MessageId":7,"Kind":"Reply",
            "SentAt":"1970-01-01T00:00:00+00:00"}]}
            """;
        string path = Path.Combine(_sandbox.DataFolder, SentMessagesState.FileName);
        await File.WriteAllTextAsync(path, content);

        SentMessagesState restored = GetStore().GetState();

        SentMessage message = Assert.Single(restored.Messages);
        Assert.False(message.IsAgreement);
        Assert.False(message.IsQuestion);
        Assert.False(message.IsAnswered);
    }

    public void Dispose()
    {
        _sandbox.Dispose();
    }

    private static SentMessagesState BuildState()
    {
        SentMessage message = new()
        {
            Chat = new() { SessionId = "chat", GroupId = FakeGroup.GroupId },
            MessageId = MessageId,
            Kind = SentMessageKind.Claim,
            SentAt = DateTimeOffset.UnixEpoch,
        };
        return new() { Messages = [message] };
    }

    private IStateStore<SentMessagesState> GetStore()
    {
        return _sandbox.GetService<IStateStore<SentMessagesState>>();
    }
}
