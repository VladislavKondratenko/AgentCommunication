using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace AgentCommunication.Host.Features.Delivery.Questions;

/// <summary>Стежить за реакціями власника на запитання чатів, доки процес живий (X63).</summary>
internal sealed class QuestionWorker : BackgroundService
{
    // X63: людина відповідає не миттєво, а частіші запити лише наближали б обмеження Telegram.
    private static readonly TimeSpan CheckPeriod = TimeSpan.FromSeconds(15);

    private readonly IQuestionPoller _poller;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<QuestionWorker> _logger;

    public QuestionWorker(IQuestionPoller poller, TimeProvider timeProvider, ILogger<QuestionWorker> logger)
    {
        _poller = poller;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        Exception? failure = null;
        while (stoppingToken.IsCancellationRequested is false)
        {
            await Task.Delay(CheckPeriod, _timeProvider, stoppingToken);
            Exception? previous = failure;
            failure = await FindFailureAsync(stoppingToken);
            WriteChange(failure, previous);
        }
    }

    // Виняток із BackgroundService зупинив би весь процес, а з ним і доставку.
    private async ValueTask<Exception?> FindFailureAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _poller.CheckQuestionsAsync(cancellationToken);
            return null;
        }
        catch (Exception exception) when (cancellationToken.IsCancellationRequested is false)
        {
            return exception;
        }
    }

    // Збій, що повторюється, потрапляє в журнал один раз.
    private void WriteChange(Exception? failure, Exception? previous)
    {
        if (failure is not null && previous is null)
        {
            _logger.LogError(failure, "Збій перевірки запитань до власника, повторюємо");
        }
        else if (failure is null && previous is not null)
        {
            _logger.LogInformation("Перевірка запитань до власника відновилася");
        }
    }
}
