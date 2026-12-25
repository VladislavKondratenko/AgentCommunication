using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

namespace AgentCommunication.Host.Tests.Features.Claims.Mocks;

/// <summary>Журнал у пам'яті: рівні записів у порядку появи.</summary>
internal sealed class LogRecorder : ILoggerProvider, ILogger
{
    private readonly ConcurrentQueue<LogLevel> _levels = new();

    public IReadOnlyList<LogLevel> Levels => [.. _levels];

    public ILogger CreateLogger(string categoryName)
    {
        return this;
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
        _levels.Enqueue(logLevel);
    }

    public void Dispose()
    {
    }
}
