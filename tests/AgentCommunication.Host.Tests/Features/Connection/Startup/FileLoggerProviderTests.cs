using AgentCommunication.Host.Features.Connection.Startup;
using AgentCommunication.Host.Tests.Features.Projects.Mocks;
using Microsoft.Extensions.Logging;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Connection.Startup;

public sealed class FileLoggerProviderTests : IDisposable
{
    private const string LogName = "host.log";
    private const string PreviousLogName = "host.previous.log";
    private const string Category = "AgentCommunication.Tests";

    private readonly TemporaryFolder _folder = new();
    private readonly FileLoggerProvider _provider;

    public FileLoggerProviderTests()
    {
        LogFile file = new(_folder.Path);
        _provider = new(file, TimeProvider.System);
    }

    [Fact(DisplayName = "У журналі є тип винятку, але немає його тексту: там може бути номер телефону")]
    public void Log_WhenExceptionHasSecret()
    {
        const string secret = "+380000000000";
        InvalidOperationException inner = new(secret);
        IOException exception = new(secret, inner);
        ILogger logger = _provider.CreateLogger(Category);

        logger.LogError(exception, "Збій {Code}", nameof(IOException));

        string text = File.ReadAllText(Path.Combine(_folder.Path, LogName));
        Assert.Contains(Category, text, StringComparison.Ordinal);
        Assert.Contains(nameof(InvalidOperationException), text, StringComparison.Ordinal);
        Assert.DoesNotContain(secret, text, StringComparison.Ordinal);
    }

    [Fact(DisplayName = "Повний журнал стає попереднім, а новий починається спочатку")]
    public void Log_WhenFileIsFull()
    {
        const int fullLength = 1024 * 1024;
        string fullContent = new('x', fullLength);
        string path = _folder.WriteFile(LogName, fullContent);
        ILogger logger = _provider.CreateLogger(Category);

        logger.LogInformation("Новий запис");

        FileInfo current = new(path);
        string previousPath = Path.Combine(_folder.Path, PreviousLogName);
        Assert.True(File.Exists(previousPath));
        Assert.True(current.Length < fullLength);
    }

    public void Dispose()
    {
        _provider.Dispose();
        _folder.Dispose();
    }
}
