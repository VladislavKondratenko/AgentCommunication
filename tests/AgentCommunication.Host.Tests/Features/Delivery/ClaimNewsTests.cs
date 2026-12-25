using AgentCommunication.Domain.Messages;
using AgentCommunication.Host.Tests.Features.Claims.Mocks;
using AgentCommunication.Host.Tests.Features.Delivery.Mocks;
using AgentCommunication.Protocol.Agents;
using AgentCommunication.Telegram;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Delivery;

public sealed class ClaimNewsTests : IAsyncLifetime
{
    private const string Main = "main";
    private const string Worker = "worker";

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

    [Fact(DisplayName = "Чужа заявка без перетину приходить оркестраторові, але чат не будить")]
    public async Task News_WhenClaimIsForeign()
    {
        await _sandbox.SetOrchestratorAsync(Main, _token);
        GroupMessage claim = await _sandbox.PublishAsync(_sandbox.AddColleagueClaim("docs"));
        await _sandbox.SendSignalsAsync(_token);

        IReadOnlyList<InboxMessage> received = await _sandbox.OpenChatAsync(Main, _token);

        InboxMessage news = Assert.Single(received);
        Assert.Equal(InboxMessageKind.ClaimNews, news.Kind);
        Assert.Equal(claim, news.Message);
        Assert.Empty(_sandbox.Messenger.Sent);
    }

    [Fact(DisplayName = "Заявка з перетином — лише чатові-власникові, оркестраторові новиною не дублюється")]
    public async Task News_WhenClaimOverlaps()
    {
        await _sandbox.SetOrchestratorAsync(Main, _token);
        await _sandbox.SubmitAsync(Worker, "src", _token);
        await _sandbox.PublishAsync(_sandbox.AddColleagueClaim("src"));

        IReadOnlyList<InboxMessage> main = await _sandbox.OpenChatAsync(Main, _token);
        IReadOnlyList<InboxMessage> worker = await _sandbox.OpenChatAsync(Worker, _token);

        InboxMessage overlap = Assert.Single(worker);
        Assert.Equal(InboxMessageKind.OverlappingClaim, overlap.Kind);
        Assert.Empty(main);
    }

    [Theory(DisplayName = "Закриття: непрочитана новина про заявку зникає разом із ним, після прочитаної — приходить")]
    [InlineData(false)]
    [InlineData(true)]
    public async Task News_WhenClaimIsClosed(bool isClaimRead)
    {
        await _sandbox.SetOrchestratorAsync(Main, _token);
        GroupMessage claim = await _sandbox.PublishAsync(_sandbox.AddColleagueClaim("docs"));
        if (isClaimRead)
        {
            await _sandbox.OpenChatAsync(Main, _token);
        }

        GroupMessage closing = _sandbox.Group.AddReply(FakeGroup.ColleagueId, "🤖 Готово", claim.Id);
        GroupMessage[] expected = isClaimRead ? [closing] : [];
        await _sandbox.PublishAsync(closing);
        IReadOnlyList<InboxMessage> received = await _sandbox.OpenChatAsync(Main, _token);

        IEnumerable<GroupMessage> messages = received.Select(x => x.Message);
        Assert.Equal(expected, messages);
    }

    [Fact(DisplayName = "Заявка й закриття, пропущені за час розриву, новин не лишають")]
    public async Task News_WhenBothAreMissed()
    {
        await _sandbox.SetOrchestratorAsync(Main, _token);
        GroupMessage claim = _sandbox.AddColleagueClaim("docs");
        _sandbox.Group.AddReply(FakeGroup.ColleagueId, "🤖 Знято", claim.Id);

        await _sandbox.RestoreConnectionAsync(_token);
        IReadOnlyList<InboxMessage> received = await _sandbox.OpenChatAsync(Main, _token);

        Assert.Empty(received);
    }

    [Fact(DisplayName = "Зберігаються лише 20 найновіших новин")]
    public async Task News_WhenTooMany()
    {
        const int publishedCount = 22;
        const int keptCount = 20;
        await _sandbox.SetOrchestratorAsync(Main, _token);
        List<GroupMessage> published = [];
        for (int index = 0; index < publishedCount; index++)
        {
            GroupMessage claim = _sandbox.AddColleagueClaim("docs");
            await _sandbox.PublishAsync(claim);
            published.Add(claim);
        }

        IReadOnlyList<InboxMessage> received = await ReadAllAsync();

        IEnumerable<GroupMessage> expected = published.TakeLast(keptCount);
        IEnumerable<GroupMessage> actual = received.Select(x => x.Message);
        Assert.Equal(expected, actual);
    }

    [Fact(DisplayName = "Непрочитана новина після редагування перетнулася із заявкою чату: лист отримує він")]
    public async Task News_WhenEditedToOverlap()
    {
        await _sandbox.SetOrchestratorAsync(Main, _token);
        await _sandbox.SubmitAsync(Worker, "src", _token);
        GroupMessage claim = await _sandbox.PublishAsync(_sandbox.AddColleagueClaim("docs"));
        string text = claim.Text.Replace("docs", "src", StringComparison.Ordinal);
        GroupMessage edited = claim with { Text = text, EditedAt = claim.SentAt };

        await _sandbox.PublishAsync(GroupEventKind.Edited, edited, _token);
        IReadOnlyList<InboxMessage> main = await _sandbox.OpenChatAsync(Main, _token);
        IReadOnlyList<InboxMessage> worker = await _sandbox.OpenChatAsync(Worker, _token);

        InboxMessage overlap = Assert.Single(worker);
        Assert.Equal(InboxMessageKind.OverlappingClaim, overlap.Kind);
        Assert.Empty(main);
    }

    // Скринька віддає листи порціями.
    private async ValueTask<IReadOnlyList<InboxMessage>> ReadAllAsync()
    {
        List<InboxMessage> received = [];
        IReadOnlyList<InboxMessage> portion = await _sandbox.OpenChatAsync(Main, _token);
        while (portion.Count > 0)
        {
            received.AddRange(portion);
            portion = await _sandbox.OpenChatAsync(Main, _token);
        }

        return received;
    }
}
