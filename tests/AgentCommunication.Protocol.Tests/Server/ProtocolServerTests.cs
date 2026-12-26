using System.IO.Pipes;
using AgentCommunication.Domain.Connection;
using AgentCommunication.Domain.Errors;
using AgentCommunication.Protocol.Agents;
using AgentCommunication.Protocol.Channel;
using AgentCommunication.Protocol.Tests.Mocks;
using AutoFixture.Xunit2;
using NSubstitute;
using Xunit;

namespace AgentCommunication.Protocol.Tests.Server;

public sealed class ProtocolServerTests
{
    private const string ResetLoginLine = """{"Method":"ResetLogin"}""";

    [Theory(DisplayName = "Багато одночасних довгих запитів не заважають іншим запитам"), AutoData]
    public async Task RunAsync_WhenManyClientsWait(AgentSession session, InboxMessage message)
    {
        const int WaitingCount = 20;
        await using TestChannel channel = new();
        TaskCompletionSource<IReadOnlyList<InboxMessage>> arrival = BuildSignal<IReadOnlyList<InboxMessage>>();
        channel.AgentHost
            .ReadNewMessagesAsync(session, Arg.Any<CancellationToken>())
            .Returns(_ => new ValueTask<IReadOnlyList<InboxMessage>>(arrival.Task));
        channel.StartServer();

        Task<IReadOnlyList<InboxMessage>>[] waiting =
            [.. Enumerable.Range(0, WaitingCount).Select(_ => ReadMessagesAsync(channel, session, channel.Token))];
        await channel.WindowClient.ResetLoginAsync(channel.Token);
        arrival.SetResult([message]);
        IReadOnlyList<InboxMessage>[] results = await Task.WhenAll(waiting);

        InboxMessage[] expected = [message];
        Assert.All(results, x => Assert.Equivalent(expected, x, strict: true));
    }

    [Theory(DisplayName = "Клієнт пішов — очікування на сервері скасовано"), AutoData]
    public async Task RunAsync_WhenClientDisconnects(AgentSession session)
    {
        await using TestChannel channel = new();
        TaskCompletionSource<bool> started = BuildSignal<bool>();
        TaskCompletionSource<bool> cancelled = BuildSignal<bool>();
        ConfigureEndlessWait(channel, started, cancelled);
        using CancellationTokenSource client = CancellationTokenSource.CreateLinkedTokenSource(channel.Token);
        channel.StartServer();

        Task waiting = ReadMessagesAsync(channel, session, client.Token);
        await started.Task.WaitAsync(channel.Token);
        await client.CancelAsync();
        bool isCancelled = await cancelled.Task.WaitAsync(channel.Token);

        Assert.True(isCancelled);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => waiting);
    }

    [Theory(DisplayName = "Зупинка сервера скасовує обробку й завершується без винятку"), AutoData]
    public async Task RunAsync_WhenStopped(AgentSession session)
    {
        await using TestChannel channel = new();
        TaskCompletionSource<bool> started = BuildSignal<bool>();
        TaskCompletionSource<bool> cancelled = BuildSignal<bool>();
        ConfigureEndlessWait(channel, started, cancelled);
        channel.StartServer();

        Task waiting = ReadMessagesAsync(channel, session, channel.Token);
        await started.Task.WaitAsync(channel.Token);
        await channel.StopServerAsync(channel.Token);
        DomainException exception = await Assert.ThrowsAsync<DomainException>(() => waiting);

        Assert.True(cancelled.Task.IsCompleted);
        Assert.Equal(ErrorCode.DeliveryUnknown, exception.Code);
    }

    [Theory(DisplayName = "Пошкоджений запит отримує InvalidInput, сервер працює далі")]
    [InlineData("не json")]
    [InlineData("null")]
    [InlineData("{}")]
    [InlineData("""{"Method":"FormatDisk"}""")]
    [InlineData("""{"Method":"None"}""")]
    [InlineData("""{"Method":9}""")]
    [InlineData("""{"Method":"StartLogin"}""")]
    [InlineData("""{"Method":"StartLogin","Payload":{"ApiId":"text"}}""")]
    [InlineData("""{"Method":"GetRepository","Payload":null}""")]
    public async Task RunAsync_WhenRequestIsCorrupt(string line)
    {
        await using TestChannel channel = new();
        channel.StartServer();

        ChannelResponse? refusal = await channel.SendRawAsync(line, channel.Token);
        ChannelResponse? next = await channel.SendRawAsync(ResetLoginLine, channel.Token);

        Assert.Equal(ErrorCode.InvalidInput, refusal?.Error?.Code);
        Assert.NotNull(next);
        Assert.Null(next.Error);
    }

    [Fact(DisplayName = "Завеликий запит отримує InvalidInput, сервер працює далі")]
    public async Task RunAsync_WhenRequestIsTooLarge()
    {
        const int SizeFactor = 3;
        await using TestChannel channel = new();
        string line = new('a', ChannelLimits.MaximumRequestBytes * SizeFactor);
        channel.StartServer();

        ChannelResponse? refusal = await channel.SendRawAsync(line, channel.Token);
        ChannelResponse? next = await channel.SendRawAsync(ResetLoginLine, channel.Token);

        Assert.Equal(ErrorCode.InvalidInput, refusal?.Error?.Code);
        Assert.NotNull(next);
        Assert.Null(next.Error);
    }

    [Fact(DisplayName = "Клієнт, що пішов без запиту, не зупиняє сервер")]
    public async Task RunAsync_WhenClientLeavesSilently()
    {
        await using TestChannel channel = new();
        channel.StartServer();

        NamedPipeClientStream silent = await channel.OpenRawAsync(channel.Token);
        await silent.DisposeAsync();
        ChannelResponse? next = await channel.SendRawAsync(ResetLoginLine, channel.Token);

        Assert.NotNull(next);
        Assert.Null(next.Error);
    }

    [Theory(DisplayName = "Неочікуваний виняток — Internal без подробиць, секрету немає ні у відповіді, ні в лозі"), AutoData]
    public async Task RunAsync_WhenHostFails(LoginAnswer answer)
    {
        await using TestChannel channel = new();
        InvalidOperationException failure = new(answer.Value);
        channel.WindowHost
            .SubmitLoginAnswerAsync(Arg.Any<LoginAnswer>(), Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromException(failure));
        channel.StartServer();

        DomainException exception = await Assert.ThrowsAsync<DomainException>(
            async () => await channel.WindowClient.SubmitLoginAnswerAsync(answer, channel.Token));

        Assert.Equal(ErrorCode.Internal, exception.Code);
        Assert.DoesNotContain(answer.Value, exception.Message);
        Assert.NotEmpty(channel.LogMessages);
        Assert.All(channel.LogMessages, x => Assert.DoesNotContain(answer.Value, x));
    }

    private static TaskCompletionSource<T> BuildSignal<T>()
    {
        return new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
    }

    private static Task<IReadOnlyList<InboxMessage>> ReadMessagesAsync(
        TestChannel channel,
        AgentSession session,
        CancellationToken cancellationToken)
    {
        return channel.AgentClient.ReadNewMessagesAsync(session, cancellationToken).AsTask();
    }

    private static void ConfigureEndlessWait(
        TestChannel channel,
        TaskCompletionSource<bool> started,
        TaskCompletionSource<bool> cancelled)
    {
        channel.AgentHost
            .ReadNewMessagesAsync(Arg.Any<AgentSession>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                CancellationToken cancellationToken = call.Arg<CancellationToken>();
                cancellationToken.Register(() => cancelled.TrySetResult(true));
                started.TrySetResult(true);
                return WaitForeverAsync(cancellationToken);
            });
    }

    private static async ValueTask<IReadOnlyList<InboxMessage>> WaitForeverAsync(CancellationToken cancellationToken)
    {
        await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);

        return [];
    }
}
