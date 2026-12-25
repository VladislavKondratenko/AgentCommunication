using AgentCommunication.Desktop.Resources;
using AgentCommunication.Domain.Errors;
using Microsoft.Extensions.Logging;

namespace AgentCommunication.Desktop.Features.Shared.Hosting;

internal sealed class HostActionRunner : IHostActionRunner
{
    private readonly ILogger<HostActionRunner> _logger;

    public HostActionRunner(ILogger<HostActionRunner> logger)
    {
        _logger = logger;
    }

    public async ValueTask<string?> RunAsync(Func<CancellationToken, ValueTask> action, CancellationToken cancellationToken)
    {
        try
        {
            await action(cancellationToken);
            return null;
        }
        catch (DomainException exception)
        {
            return string.IsNullOrWhiteSpace(exception.Message) ? Texts.UnexpectedError : exception.Message;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return Texts.ActionCancelled;
        }
        catch (Exception exception)
        {
            // Лише тип: у тексті стороннього винятку може опинитися введене людиною (A15).
            string exceptionType = exception.GetType().Name;
            _logger.LogError("Дія вікна завершилася винятком {ExceptionType}", exceptionType);
            return Texts.UnexpectedError;
        }
    }
}
