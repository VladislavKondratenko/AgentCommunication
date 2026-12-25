using System.IO.Pipes;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using AgentCommunication.Protocol.Agents;

namespace AgentCommunication.Host.Features.Delivery.Wake;

internal sealed class SessionMessenger : ISessionMessenger
{
    private const string LocalMachine = ".";
    private const string WindowsPipePrefix = @"\\.\pipe\";
    private const string ParentFolder = "..";
    private const char UnixRoot = '/';
    // CurrentUserOnly обов'язковий: токен не має піти в канал, який відкрив інший користувач.
    private const PipeOptions ClientOptions = PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly;

    // Завислий чат не має затримувати інших.
    private static readonly TimeSpan CallTimeout = TimeSpan.FromSeconds(2);

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private readonly TimeProvider _timeProvider;

    public SessionMessenger(TimeProvider timeProvider)
    {
        _timeProvider = timeProvider;
    }

    public ValueTask<bool> TrySendAsync(SessionLink link, string text, CancellationToken cancellationToken)
    {
        byte[] content = BuildContent(link.Token, text);
        return TryCallAsync(link.Address, content, cancellationToken);
    }

    public ValueTask<bool> IsAliveAsync(SessionLink link, CancellationToken cancellationToken)
    {
        return TryCallAsync(link.Address, ReadOnlyMemory<byte>.Empty, cancellationToken);
    }

    // Рядок auth описано в https://code.claude.com/docs/en/cross-session-messaging. Формат рядка user там не описано:
    // його перевірено пробою 2026-12-25 на Claude Code 2.1.355 і 2.1.358 у Windows, тож нова версія може його змінити.
    private static byte[] BuildContent(string token, string text)
    {
        SessionAuthLine auth = new() { Token = token };
        SessionUserMessage message = new() { Content = text };
        SessionUserLine user = new() { Message = message };
        string authJson = JsonSerializer.Serialize(auth, JsonOptions);
        string userJson = JsonSerializer.Serialize(user, JsonOptions);
        return Encoding.UTF8.GetBytes($"{authJson}\n{userJson}\n");
    }

    private static string? FindPipeName(string address)
    {
        if (OperatingSystem.IsWindows() is false)
        {
            // Абсолютний шлях .NET відкриває як unix-сокет без змін.
            return address.StartsWith(UnixRoot) ? address : null;
        }

        // «..» у назві вивело б за межі локальних каналів, зокрема на мережевий шлях.
        bool isLocalPipe = address.StartsWith(WindowsPipePrefix, StringComparison.OrdinalIgnoreCase)
            && address.Length > WindowsPipePrefix.Length
            && address.Contains(ParentFolder, StringComparison.Ordinal) is false;
        return isLocalPipe ? address[WindowsPipePrefix.Length..] : null;
    }

    private static async ValueTask WriteAsync(
        string pipeName, ReadOnlyMemory<byte> content, CancellationToken cancellationToken)
    {
        await using NamedPipeClientStream stream = new(LocalMachine, pipeName, PipeDirection.InOut, ClientOptions);
        await stream.ConnectAsync(cancellationToken);
        if (content.IsEmpty)
        {
            return;
        }

        await stream.WriteAsync(content, cancellationToken);
        await stream.FlushAsync(cancellationToken);
    }

    private async ValueTask<bool> TryCallAsync(
        string address, ReadOnlyMemory<byte> content, CancellationToken cancellationToken)
    {
        if (FindPipeName(address) is not string pipeName)
        {
            return false;
        }

        using CancellationTokenSource timeout = new(CallTimeout, _timeProvider);
        using CancellationTokenSource limit =
            CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeout.Token);
        try
        {
            await WriteAsync(pipeName, content, limit.Token);
            return true;
        }
        catch (Exception) when (cancellationToken.IsCancellationRequested is false)
        {
            // Причина не важить: чат закрито, завис чи чужий — писати в цей канал більше не можна.
            return false;
        }
    }
}
