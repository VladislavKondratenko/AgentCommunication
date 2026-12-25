using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

namespace AgentCommunication.Protocol.Tests.Mocks;

internal sealed class RecordingLogger<T> : ILogger<T>
{
    private readonly ConcurrentQueue<string> _messages;

    public RecordingLogger(ConcurrentQueue<string> messages)
    {
        _messages = messages;
    }

    public IDisposable? BeginScope<TState>(TState state)
        where TState : notnull
    {
        return null;
    }

    public bool IsEnabled(LogLevel logLevel)
    {
        return true;
    }

    public void Log<TState>(
        LogLevel logLevel,
        EventId eventId,
        TState state,
        Exception? exception,
        Func<TState, Exception?, string> formatter)
    {
        string message = formatter(state, exception);
        _messages.Enqueue($"{message} {exception}");
    }
}
