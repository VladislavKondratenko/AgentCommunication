using AgentCommunication.Domain.Errors;
using AgentCommunication.Host.Features.Claims;
using AgentCommunication.Host.Features.Claims.History;
using AgentCommunication.Host.Features.Delivery.Inbox;
using AgentCommunication.Host.Resources;
using AgentCommunication.Host.Tests.Features.Claims.Mocks;
using AgentCommunication.Host.Tests.Features.Delivery.Mocks;
using AgentCommunication.Protocol.Agents;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Delivery;

public sealed class OrchestratorAppointmentTests : IAsyncLifetime
{
    private const string Main = "main";
    private const string Other = "other";

    private static readonly TimeSpan SilencePeriod = TimeSpan.FromMinutes(15);
    private static readonly TimeSpan LongSilence = SilencePeriod + TimeSpan.FromSeconds(1);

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

    [Fact(DisplayName = "Роль переживає перезапуск, повтор нічого не змінює, з'єднання з Telegram не потрібне")]
    public async Task Appoint_WhenRepeatedAndRestarted()
    {
        _sandbox.SetConnected(false);

        await _sandbox.SetOrchestratorAsync(Main, _token);
        await _sandbox.SetOrchestratorAsync(Main, _token);
        _sandbox.ReopenServices();

        Assert.Equal(Main, FindOrchestratorId());
    }

    [Fact(DisplayName = "Роль у досяжного чату: без заміни — відмова з поясненням, із заміною — новий оркестратор")]
    public async Task Appoint_WhenOtherIsReachable()
    {
        await _sandbox.SetOrchestratorAsync(Main, _token);

        DomainException exception = await Assert.ThrowsAsync<DomainException>(
            () => _sandbox.SetOrchestratorAsync(Other, _token).AsTask());
        string? afterRefusal = FindOrchestratorId();
        await _sandbox.ReplaceOrchestratorAsync(Other, _token);

        Assert.Equal(ErrorCode.OrchestratorTaken, exception.Code);
        Assert.Equal(Texts.Delivery_OrchestratorTaken, exception.Message);
        Assert.Equal(Main, afterRefusal);
        Assert.Equal(Other, FindOrchestratorId());
    }

    [Fact(DisplayName = "Недосяжного оркестратора, що мовчить понад 15 хвилин, замінює без питань")]
    public async Task Appoint_WhenOtherIsClosed()
    {
        await _sandbox.SetOrchestratorAsync(Main, _token);
        await _sandbox.CloseChatAsync(Main, _token);
        _sandbox.AdvanceTime(LongSilence);

        await _sandbox.SetOrchestratorAsync(Other, _token);

        Assert.Equal(Other, FindOrchestratorId());
    }

    [Fact(DisplayName = "Оркестратор без каналу звертався за останні 15 хвилин: без явної заміни — відмова")]
    public async Task Appoint_WhenOtherIsSeenRecently()
    {
        await _sandbox.SetOrchestratorAsync(Main, _token);
        await _sandbox.CloseChatAsync(Main, _token);
        _sandbox.AdvanceTime(SilencePeriod);

        DomainException exception = await Assert.ThrowsAsync<DomainException>(
            () => _sandbox.SetOrchestratorAsync(Other, _token).AsTask());

        Assert.Equal(ErrorCode.OrchestratorTaken, exception.Code);
        Assert.Equal(Main, FindOrchestratorId());
    }

    [Fact(DisplayName = "Після /clear той самий процес із новою сесією бере роль без заміни")]
    public async Task Appoint_WhenSessionIsCleared()
    {
        await _sandbox.SetOrchestratorAsync(Main, _token);
        SessionLink link = new() { Address = Main, Token = "token" };
        AgentSession cleared = HostSandbox.BuildSession(Other) with { Link = link };
        OrchestratorRequest request = new() { Session = cleared, IsReplacing = false };

        await _sandbox.Agents.SetOrchestratorAsync(request, _token);

        Assert.Equal(Other, FindOrchestratorId());
    }

    [Fact(DisplayName = "Роль забувається разом із групою, яку прибрали з проєктів")]
    public async Task Forget_WhenProjectIsRemoved()
    {
        await _sandbox.SetOrchestratorAsync(Main, _token);
        _sandbox.SetProjects(FakeGroup.OtherGroupId);

        await _sandbox.ReadMissedAsync(_token);

        Assert.Null(FindOrchestratorId());
    }

    [Theory(DisplayName = "Роль чату, що не звертався довше за вікно історії, забувається")]
    [InlineData(0, true)]
    [InlineData(1, false)]
    public async Task Forget_WhenChatIsSilent(int extraSeconds, bool isKept)
    {
        TimeSpan silence = HistoryWindow.Length + TimeSpan.FromSeconds(extraSeconds);
        await _sandbox.SetOrchestratorAsync(Main, _token);
        _sandbox.AdvanceTime(silence);

        await _sandbox.ReadMissedAsync(_token);

        bool hasOrchestrator = FindOrchestratorId() is not null;
        Assert.Equal(isKept, hasOrchestrator);
    }

    private string? FindOrchestratorId()
    {
        AgentChat? orchestrator = _sandbox.GetService<IChatInbox>().FindOrchestrator(FakeGroup.GroupId);
        return orchestrator?.SessionId;
    }
}
