using AgentCommunication.Protocol.Channel;
using Microsoft.Extensions.Logging;

namespace AgentCommunication.Protocol.Server;

// Сам канал єдиності не гарантує: Windows дозволяє кілька серверів з одним іменем, а на Unix новий сервер мовчки
// забирає сокет у попереднього. Замок на файлі система знімає навіть після аварійного завершення.
internal sealed class HostLock : IHostLock
{
    private const string LockFileName = "host.lock";

    private readonly ChannelOptions _options;
    private readonly ILogger<HostLock> _logger;

    public HostLock(ChannelOptions options, ILogger<HostLock> logger)
    {
        _options = options;
        _logger = logger;
    }

    public IDisposable? TryAcquire()
    {
        DataFolder.Create(_options.DataFolder);
        string lockPath = Path.Combine(_options.DataFolder, LockFileName);
        try
        {
            return new FileStream(lockPath, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        }
        catch (IOException)
        {
            _logger.LogInformation("Фоновий процес для цієї теки даних уже працює");
            return null;
        }
    }
}
