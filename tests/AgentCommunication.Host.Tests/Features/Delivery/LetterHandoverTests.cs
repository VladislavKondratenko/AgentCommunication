using AgentCommunication.Domain.Messages;
using AgentCommunication.Host.Tests.Features.Claims.Mocks;
using AgentCommunication.Host.Tests.Features.Delivery.Mocks;
using AgentCommunication.Protocol.Agents;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Delivery;

public sealed class LetterHandoverTests : IAsyncLifetime
{
    private const string Main = "main";
    private const string Worker = "worker";
    private const string Other = "other";

    private readonly HostSandbox _sandbox = new();
    private readonly CancellationToken _token = CancellationToken.None;

    public async Task InitializeAsync()
    {
        await _sandbox.ReadMissedAsync(_token);
    }

    public Task DisposeAsync()
    {
        _sandbox.Dispose();
        return Task.CompletedTask;
    }

    [Theory(DisplayName = "Відповідь закритому чатові переходить оркестраторові лише понад 15 хвилин після його звернення")]
    [InlineData(900, Worker)]
    [InlineData(901, Main)]
    public async Task Reply_WhenChatIsClosed(int silenceSeconds, string expectedChat)
    {
        SubmitClaimResult claim = await _sandbox.SubmitAsync(Worker, "src", _token);
        await _sandbox.SetOrchestratorAsync(Main, _token);
        GroupMessage reply = _sandbox.Group.AddReply(FakeGroup.ColleagueId, "Чи жива?", claim.ClaimId);
        await _sandbox.PublishAsync(reply);
        TimeSpan silence = TimeSpan.FromSeconds(silenceSeconds);
        _sandbox.AdvanceTime(silence);

        IReadOnlyList<InboxMessage> main = await _sandbox.OpenChatAsync(Main, _token);
        IReadOnlyList<InboxMessage> worker = await _sandbox.OpenChatAsync(Worker, _token);

        string actualChat = main.Count > 0 ? Main : Worker;
        InboxMessage received = Assert.Single([.. main, .. worker]);
        Assert.Equal(expectedChat, actualChat);
        Assert.Equal(InboxMessageKind.ReplyToClaim, received.Kind);
    }

    [Fact(DisplayName = "Досяжний чат, хоч би скільки мовчав, свої листи зберігає")]
    public async Task Reply_WhenChatIsReachable()
    {
        SubmitClaimResult claim = await _sandbox.SubmitAsync(Worker, "src", _token);
        await _sandbox.OpenChatAsync(Worker, _token);
        await _sandbox.SetOrchestratorAsync(Main, _token);
        GroupMessage reply = _sandbox.Group.AddReply(FakeGroup.ColleagueId, "Чи жива?", claim.ClaimId);
        await _sandbox.PublishAsync(reply);
        _sandbox.AdvanceTime(TimeSpan.FromHours(1));

        IReadOnlyList<InboxMessage> main = await _sandbox.OpenChatAsync(Main, _token);
        IReadOnlyList<InboxMessage> worker = await _sandbox.OpenChatAsync(Worker, _token);

        Assert.Empty(main);
        Assert.Single(worker);
    }

    [Fact(DisplayName = "Перетин із заявками двох закритих чатів: один сигнал і один лист оркестраторові, без новини")]
    public async Task Overlap_WhenSeveralChatsAreClosed()
    {
        await _sandbox.SubmitAsync(Worker, "src", _token);
        await _sandbox.SubmitAsync(Other, "src", _token);
        await _sandbox.SetOrchestratorAsync(Main, _token);
        await _sandbox.PublishAsync(_sandbox.AddColleagueClaim("src"));
        _sandbox.AdvanceTime(TimeSpan.FromHours(1));
        await _sandbox.SendSignalsAsync(_token);

        IReadOnlyList<InboxMessage> first = await _sandbox.OpenChatAsync(Main, _token);
        IReadOnlyList<InboxMessage> second = await _sandbox.OpenChatAsync(Main, _token);

        InboxMessage received = Assert.Single(first);
        Assert.Equal(InboxMessageKind.OverlappingClaim, received.Kind);
        Assert.Single(_sandbox.Messenger.Sent);
        Assert.Empty(second);
    }

    [Fact(DisplayName = "Відповідь самого оркестратора закритому чатові до нього не повертається")]
    public async Task Reply_WhenOrchestratorIsSender()
    {
        SubmitClaimResult claim = await _sandbox.SubmitAsync(Worker, "src", _token);
        await _sandbox.SetOrchestratorAsync(Main, _token);
        await _sandbox.SendReplyAsync(Main, claim.ClaimId);
        _sandbox.AdvanceTime(TimeSpan.FromHours(1));

        IReadOnlyList<InboxMessage> main = await _sandbox.OpenChatAsync(Main, _token);

        Assert.Empty(main);
    }

    [Fact(DisplayName = "Без оркестратора відповідь чекає на свій чат")]
    public async Task Reply_WhenNoOrchestrator()
    {
        SubmitClaimResult claim = await _sandbox.SubmitAsync(Worker, "src", _token);
        GroupMessage reply = _sandbox.Group.AddReply(FakeGroup.ColleagueId, "Чи жива?", claim.ClaimId);
        await _sandbox.PublishAsync(reply);
        _sandbox.AdvanceTime(TimeSpan.FromHours(1));

        IReadOnlyList<InboxMessage> other = await _sandbox.OpenChatAsync(Other, _token);
        IReadOnlyList<InboxMessage> worker = await _sandbox.OpenChatAsync(Worker, _token);

        Assert.Empty(other);
        Assert.Single(worker);
    }
}
