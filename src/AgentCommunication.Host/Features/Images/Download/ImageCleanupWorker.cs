using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace AgentCommunication.Host.Features.Images.Download;

/// <summary>Стирає застарілі зображення, навіть коли нових ніхто не завантажує (X52).</summary>
internal sealed class ImageCleanupWorker : BackgroundService
{
    private static readonly TimeSpan CheckPeriod = TimeSpan.FromMinutes(10);

    private readonly IImageFolder _folder;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<ImageCleanupWorker> _logger;

    public ImageCleanupWorker(IImageFolder folder, TimeProvider timeProvider, ILogger<ImageCleanupWorker> logger)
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
            _logger.LogError(exception, "Не вдалося прибрати тимчасові зображення, спробуємо пізніше");
        }
    }
}
