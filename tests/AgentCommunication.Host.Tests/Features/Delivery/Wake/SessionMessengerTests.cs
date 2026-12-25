using System.IO.Pipes;
using AgentCommunication.Host.Features.Delivery.Wake;
using AgentCommunication.Host.Tests.Features.Claims.Mocks;
using AgentCommunication.Protocol.Agents;
using Microsoft.Extensions.Time.Testing;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Delivery.Wake;

public sealed class SessionMessengerTests
{
    private const string WindowsPrefix = @"\\.\pipe\";

    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    private readonly CancellationToken _token = CancellationToken.None;
    // Unix-сокет — це файл, тож там потрібен повний шлях, і не довший за 104 символи.
    private readonly string _pipeName = OperatingSystem.IsWindows()
        ? $"agentcomm-{Path.GetRandomFileName()}"
        : Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());

    [Fact(DisplayName = "Чат отримує рівно два рядки: дозвіл і повідомлення; нові рядки й лапки в тексті їх не ламають")]
    public async Task TrySend_WhenChatIsOpen()
    {
        const string text = "Є \"нове\"\nдля чату";
        const string expected = """
            {"type":"auth","token":"secret"}
            {"type":"user","message":{"role":"user","content":"Є \"нове\"\nдля чату"}}

            """;
        SessionMessenger messenger = new(TimeProvider.System);
        await using NamedPipeServerStream server = BuildServer();
        Task<string> receiving = ReadReceivedAsync(server);

        bool isSent = await messenger.TrySendAsync(BuildLink(), text, _token);
        string received = await receiving.WaitAsync(Timeout);

        string expectedLines = expected.ReplaceLineEndings("\n");
        Assert.True(isSent);
        Assert.Equal(expectedLines, received);
    }

    [Fact(DisplayName = "Перевірка каналу лише підключається й нічого не пише")]
    public async Task IsAlive_WhenChatIsOpen()
    {
        SessionMessenger messenger = new(TimeProvider.System);
        await using NamedPipeServerStream server = BuildServer();
        Task<string> receiving = ReadReceivedAsync(server);

        bool isAlive = await messenger.IsAliveAsync(BuildLink(), _token);
        string received = await receiving.WaitAsync(Timeout);

        Assert.True(isAlive);
        Assert.Empty(received);
    }

    [Fact(DisplayName = "Закритий чат — відмова після короткого очікування, а не виняток")]
    public async Task TrySend_WhenChatIsClosed()
    {
        SessionMessenger messenger = new(new HastyTimeProvider());

        bool isSent = await messenger.TrySendAsync(BuildLink(), "text", _token).AsTask().WaitAsync(Timeout);

        Assert.False(isSent);
    }

    [Theory(DisplayName = "Адреса іншого вигляду недійсна: підключення навіть не починається")]
    [InlineData("")]
    [InlineData("pipe-name")]
    [InlineData(@"\\server\pipe\name")]
    [InlineData(@"\\.\pipe\")]
    [InlineData(@"\\.\pipe\..\UNC\server\pipe\name")]
    [InlineData(@"C:\folder\file")]
    public async Task IsAlive_WhenAddressIsInvalid(string address)
    {
        // Час стоїть, тож спроба підключитися не завершилася б ніколи.
        SessionMessenger messenger = new(new FakeTimeProvider());
        SessionLink link = new() { Address = address, Token = "secret" };

        bool isAlive = await messenger.IsAliveAsync(link, _token).AsTask().WaitAsync(Timeout);

        Assert.False(isAlive);
    }

    [Fact(DisplayName = "Зупинка процесу — скасування, а не недосяжний чат")]
    public async Task TrySend_WhenCanceled()
    {
        using CancellationTokenSource cancellation = new();
        SessionMessenger messenger = new(new FakeTimeProvider());
        Task<bool> sending = messenger.TrySendAsync(BuildLink(), "text", cancellation.Token).AsTask();

        await cancellation.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => sending.WaitAsync(Timeout));
    }

    private static async Task<string> ReadReceivedAsync(NamedPipeServerStream server)
    {
        await server.WaitForConnectionAsync();
        using StreamReader reader = new(server);
        return await reader.ReadToEndAsync();
    }

    private NamedPipeServerStream BuildServer()
    {
        const int singleInstance = 1;
        const PipeOptions options = PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly;
        return new(_pipeName, PipeDirection.InOut, singleInstance, PipeTransmissionMode.Byte, options);
    }

    private SessionLink BuildLink()
    {
        string address = OperatingSystem.IsWindows() ? $"{WindowsPrefix}{_pipeName}" : _pipeName;
        return new() { Address = address, Token = "secret" };
    }
}
