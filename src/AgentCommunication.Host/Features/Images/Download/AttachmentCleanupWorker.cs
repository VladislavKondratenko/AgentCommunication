using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace AgentCommunication.Host.Features.Images.Download;

/// <summary>Стирає застарілі зображення й файли, навіть коли нових ніхто не завантажує (X52, X59).</summary>
internal sealed class AttachmentCleanupWorker : BackgroundService
{
    private static readonly TimeSpan CheckPeriod = TimeSpan.FromMinutes(10);

    private readonly IAttachmentFolder _folder;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<AttachmentCleanupWorker> _logger;

    public AttachmentCleanupWorker(IAttachmentFolder folder, TimeProvider timeProvider, ILogger<AttachmentCleanupWorker> logger)
    {
        _folder = folder;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (stoppingToken.IsCancellationRequested is false)
        {
            await TryRemoveObsoleteAsync(stoppingToken);
            await Task.Delay(CheckPeriod, _timeProvider, stoppingToken);
        }
    }

    // Виняток із BackgroundService зупинив би весь процес, а з ним і доставку.
    private async ValueTask TryRemoveObsoleteAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _folder.RemoveObsoleteAsync(cancellationToken);
        }
        catch (Exception exception) when (cancellationToken.IsCancellationRequested is false)
        {
            _logger.LogError(exception, "Не вдалося прибрати тимчасові файли, спробуємо пізніше");
        }
    }
}
