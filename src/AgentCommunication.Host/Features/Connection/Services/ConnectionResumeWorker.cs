using AgentCommunication.Telegram;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace AgentCommunication.Host.Features.Connection.Services;

/// <summary>Відновлює вхід на старті, не затримуючи відповідей вікну й командам.</summary>
internal sealed class ConnectionResumeWorker : BackgroundService
{
    private readonly ITelegramConnection _connection;
    private readonly ILogger<ConnectionResumeWorker> _logger;

    public ConnectionResumeWorker(ITelegramConnection connection, ILogger<ConnectionResumeWorker> logger)
    {
        _connection = connection;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await _connection.ResumeAsync(stoppingToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Без зв'язку процес має жити далі: увійти заново можна лише через нього.
            _logger.LogError(exception, "Не вдалося відновити вхід у Telegram");
        }
    }
}
