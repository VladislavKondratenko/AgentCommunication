using Microsoft.Extensions.Logging;

namespace AgentCommunication.Host.Features.Connection.Startup;

/// <summary>Журнал у теці даних: stdout фонового процесу ніхто не читає, а команді він зіпсував би вивід (A15).</summary>
internal sealed class FileLoggerProvider : ILoggerProvider
{
    private readonly LogFile _file;
    private readonly TimeProvider _timeProvider;

    public FileLoggerProvider(LogFile file, TimeProvider timeProvider)
    {
        _file = file;
        _timeProvider = timeProvider;
    }

    public ILogger CreateLogger(string categoryName) => new FileLogger(categoryName, _file, _timeProvider);

    public void Dispose()
    {
    }
}
