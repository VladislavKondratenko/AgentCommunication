using System.Text;
using Microsoft.Extensions.Logging;

namespace AgentCommunication.Host.Features.Connection.Startup;

internal sealed class FileLogger : ILogger
{
    private readonly string _category;
    private readonly LogFile _file;
    private readonly TimeProvider _timeProvider;

    public FileLogger(string category, LogFile file, TimeProvider timeProvider)
    {
        _category = category;
        _file = file;
        _timeProvider = timeProvider;
    }

    public IDisposable? BeginScope<TState>(TState state)
        where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => logLevel != LogLevel.None;

    public void Log<TState>(
        LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
    {
        StringBuilder entry = new();
        string message = formatter(state, exception);
        entry.AppendLine($"{_timeProvider.GetLocalNow():O} {logLevel} {_category}: {message}");

        for (Exception? current = exception; current is not null; current = current.InnerException)
        {
            // Текст винятку свідомо пропущено: бібліотеки вставляють у нього чужі дані, зокрема номер телефону (A15).
            entry.AppendLine($"{current.GetType()}");
            entry.AppendLine(current.StackTrace);
        }

        _file.AppendEntry(entry.ToString());
    }
}
