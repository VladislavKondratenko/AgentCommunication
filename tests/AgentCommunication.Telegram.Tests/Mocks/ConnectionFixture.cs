using System.Diagnostics;
using AgentCommunication.Domain.Connection;
using AgentCommunication.Telegram.Connection;
using AgentCommunication.Telegram.Feed;
using AgentCommunication.Telegram.Gateway;
using AgentCommunication.Telegram.Secrets;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace AgentCommunication.Telegram.Tests.Mocks;

/// <summary>Справжній цикл входу над підставним з'єднанням і сховищем у пам'яті.</summary>
internal sealed class ConnectionFixture : IAsyncDisposable
{
    private static readonly TimeSpan WaitLimit = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan CheckInterval = TimeSpan.FromMilliseconds(5);

    public ConnectionFixture(params Func<GatewayRequest, FakeGateway>[] gateways)
    {
        SavedLogin = new(Store);
        Factory = new(gateways);
        StatusBoard statusBoard = new();
        LoginPrompt prompt = new(statusBoard);
        GatewayHolder holder = new();

        IGroupWhitelist whitelist = Substitute.For<IGroupWhitelist>();
        GroupFeed feed = new(whitelist);
        FeedPump pump = new(whitelist, feed, NullLogger<FeedPump>.Instance);

        ConnectionSession session = new(
            Factory, SavedLogin, prompt, statusBoard, holder, pump, NullLogger<ConnectionSession>.Instance);
        ConnectionRunner runner = new(
            session, SavedLogin, statusBoard, Time, NullLogger<ConnectionRunner>.Instance);
        LoginStorage storage = new(SavedLogin, runner, statusBoard, holder);
        Connection = new(SavedLogin, runner, prompt, statusBoard, storage);
    }

    public static ApiKey Key { get; } = new() { ApiId = 1234567, ApiHash = "0123456789abcdef0123456789abcdef" };

    public TelegramConnection Connection { get; }
    public SavedLogin SavedLogin { get; }
    public MemorySecretStore Store { get; } = new();
    public FakeGatewayFactory Factory { get; }
    public InstantTimeProvider Time { get; } = new();

    public void SaveLogin()
    {
        SavedLogin.WriteKey(Key);
        SavedLogin.WriteSession(FakeGatewayFactory.SavedSession);
    }

    public async Task ResumeSavedLoginAsync()
    {
        SaveLogin();
        await Connection.ResumeAsync(CancellationToken.None);
        await WaitForStateAsync(ConnectionState.Connected);
    }

    public string? ReadErrorText(string cultureName)
    {
        using CultureScope culture = new(cultureName);
        return Connection.Status.ErrorText;
    }

    public async Task<ConnectionStatus> WaitForAsync(Func<ConnectionStatus, bool> isExpected)
    {
        Stopwatch watch = Stopwatch.StartNew();
        ConnectionStatus status = Connection.Status;
        while (isExpected(status) is false)
        {
            if (watch.Elapsed > WaitLimit)
            {
                throw new TimeoutException($"Стан не настав, останній: {status.State}.");
            }

            await Task.Delay(CheckInterval);
            status = Connection.Status;
        }

        return status;
    }

    public Task SubmitAsync(LoginAnswerKind kind, string value)
    {
        LoginAnswer answer = new() { Kind = kind, Value = value };
        return Connection.SubmitAnswerAsync(answer, CancellationToken.None).AsTask();
    }

    public Task<ConnectionStatus> WaitForStateAsync(ConnectionState state) => WaitForAsync(x => x.State == state);

    public ValueTask DisposeAsync() => Connection.DisposeAsync();
}
