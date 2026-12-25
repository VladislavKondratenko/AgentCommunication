using AgentCommunication.Domain.Connection;
using AgentCommunication.Telegram.Gateway;
using AgentCommunication.Telegram.Notices;
using AgentCommunication.Telegram.Secrets;
using Microsoft.Extensions.Logging;

namespace AgentCommunication.Telegram.Connection;

internal sealed class ConnectionRunner : IConnectionRunner
{
    private readonly IConnectionSession _session;
    private readonly ISavedLogin _savedLogin;
    private readonly IStatusBoard _statusBoard;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<ConnectionRunner> _logger;
    private CancellationTokenSource? _cancellation;
    private Task _loop = Task.CompletedTask;

    public ConnectionRunner(
        IConnectionSession session,
        ISavedLogin savedLogin,
        IStatusBoard statusBoard,
        TimeProvider timeProvider,
        ILogger<ConnectionRunner> logger)
    {
        _session = session;
        _savedLogin = savedLogin;
        _statusBoard = statusBoard;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async ValueTask StartAsync(ConnectionPlan plan)
    {
        await StopAsync();
        StatusSnapshot connecting = new() { State = ConnectionState.Connecting, Notice = plan.Notice };
        _statusBoard.Publish(connecting);

        CancellationTokenSource cancellation = new();
        _cancellation = cancellation;
        _loop = Task.Run(() => RunAsync(plan, cancellation.Token), CancellationToken.None);
    }

    public async ValueTask StopAsync()
    {
        if (_cancellation is null)
        {
            return;
        }

        await _cancellation.CancelAsync();
        await _loop;
        _cancellation.Dispose();
        _cancellation = null;
    }

    private async Task RunAsync(ConnectionPlan plan, CancellationToken cancellationToken)
    {
        try
        {
            await RunCoreAsync(plan, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Вхід почали заново або процес зупиняється: стан уже опублікує наступний крок.
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Цикл з'єднання з Telegram зупинився");
            Notice unexpected = new() { Code = NoticeCode.UnexpectedFailure };
            Notice notice = exception is GatewayException known ? known.Notice : unexpected;
            StatusSnapshot failed = new() { State = ConnectionState.Failed, Notice = notice };
            _statusBoard.Publish(failed);
        }
    }

    private async ValueTask RunCoreAsync(ConnectionPlan firstPlan, CancellationToken cancellationToken)
    {
        ConnectionPlan? plan = firstPlan;
        int failedAttempts = 0;
        while (plan is not null)
        {
            ConnectionEnd end = await _session.RunAsync(plan, cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            failedAttempts = end.WasConnected ? 1 : failedAttempts + 1;

            ConnectionRecovery recovery = RecoveryPlanner.BuildRecovery(plan, end, failedAttempts);
            PublishRecovery(recovery, end);
            await Task.Delay(recovery.Pause, _timeProvider, cancellationToken);
            plan = recovery.NextPlan;
        }
    }

    private void PublishRecovery(ConnectionRecovery recovery, ConnectionEnd end)
    {
        _logger.LogWarning("З'єднання з Telegram припинено: {Failure}", end.Reason.Failure);
        if (recovery.NextPlan is { Mode: ConnectionMode.QrLogin } && end.Reason.Failure == GatewayFailure.Revoked)
        {
            // Сеанс завершив сам Telegram: збережена сесія вже нічого не відкриє.
            _savedLogin.DeleteSession();
        }

        StatusSnapshot snapshot = new() { State = recovery.State, Notice = end.Reason.Notice };
        _statusBoard.Publish(snapshot);
    }
}
