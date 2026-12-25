using AgentCommunication.Domain.Connection;
using AgentCommunication.Telegram.Feed;
using AgentCommunication.Telegram.Gateway;
using AgentCommunication.Telegram.Notices;
using AgentCommunication.Telegram.Secrets;
using Microsoft.Extensions.Logging;

namespace AgentCommunication.Telegram.Connection;

internal sealed class ConnectionSession : IConnectionSession
{
    private readonly ITelegramGatewayFactory _gatewayFactory;
    private readonly ISavedLogin _savedLogin;
    private readonly ILoginPrompt _prompt;
    private readonly IStatusBoard _statusBoard;
    private readonly IGatewayHolder _holder;
    private readonly IFeedPump _feedPump;
    private readonly ILogger<ConnectionSession> _logger;

    public ConnectionSession(
        ITelegramGatewayFactory gatewayFactory,
        ISavedLogin savedLogin,
        ILoginPrompt prompt,
        IStatusBoard statusBoard,
        IGatewayHolder holder,
        IFeedPump feedPump,
        ILogger<ConnectionSession> logger)
    {
        _gatewayFactory = gatewayFactory;
        _savedLogin = savedLogin;
        _prompt = prompt;
        _statusBoard = statusBoard;
        _holder = holder;
        _feedPump = feedPump;
        _logger = logger;
    }

    public async ValueTask<ConnectionEnd> RunAsync(ConnectionPlan plan, CancellationToken cancellationToken)
    {
        using CancellationTokenSource attempt = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        try
        {
            return await RunAttemptAsync(plan, attempt.Token);
        }
        finally
        {
            // Потік бібліотеки може й досі чекати на людину: її відповідь цій спробі вже не потрібна.
            await attempt.CancelAsync();
            _prompt.Reset();
        }
    }

    private async ValueTask<ConnectionEnd> RunAttemptAsync(ConnectionPlan plan, CancellationToken cancellationToken)
    {
        SessionKeeper keeper = new(_savedLogin, _statusBoard, _logger);
        bool wasConnected = false;
        try
        {
            await using ITelegramGateway gateway = CreateGateway(plan, keeper, cancellationToken);
            TelegramAccount account = await RequestLoginAsync(plan, gateway, cancellationToken);
            keeper.StartSaving();
            wasConnected = true;

            await RunConnectedAsync(gateway, account, cancellationToken);
            throw new GatewayException(GatewayFailure.Unavailable, NoticeCode.ConnectionLost);
        }
        catch (GatewayException reason)
        {
            return new() { Reason = reason, WasConnected = wasConnected };
        }
        finally
        {
            keeper.StopSaving();
        }
    }

    private ITelegramGateway CreateGateway(
        ConnectionPlan plan, SessionKeeper keeper, CancellationToken cancellationToken)
    {
        StatusSnapshot connecting = new() { State = ConnectionState.Connecting, Notice = plan.Notice };
        _statusBoard.Publish(connecting);

        byte[]? savedSession = plan.Mode == ConnectionMode.Resume ? _savedLogin.ReadSession() : null;
        GatewayRequest request = new()
        {
            Key = plan.Key,
            SavedSession = savedSession ?? [],
            SaveSession = keeper.AcceptSession,
            RequestAnswer = kind => _prompt.WaitForAnswer(kind, cancellationToken),
        };
        return _gatewayFactory.Create(request);
    }

    private ValueTask<TelegramAccount> RequestLoginAsync(
        ConnectionPlan plan, ITelegramGateway gateway, CancellationToken cancellationToken)
    {
        return plan switch
        {
            { Mode: ConnectionMode.Resume } => gateway.ResumeLoginAsync(cancellationToken),
            { Mode: ConnectionMode.PhoneLogin, Phone: string phone } =>
                gateway.RequestPhoneLoginAsync(phone, cancellationToken),
            _ => gateway.RequestQrLoginAsync(PublishQrCode, cancellationToken),
        };

        void PublishQrCode(string url)
        {
            cancellationToken.ThrowIfCancellationRequested();
            StatusSnapshot waiting = new()
            {
                State = ConnectionState.WaitingForQrScan,
                QrLoginUrl = url,
                Notice = plan.Notice,
            };
            _statusBoard.Publish(waiting);
        }
    }

    private async ValueTask RunConnectedAsync(
        ITelegramGateway gateway, TelegramAccount account, CancellationToken cancellationToken)
    {
        _holder.SetCurrent(gateway);
        try
        {
            StatusSnapshot connected = new() { State = ConnectionState.Connected, Account = account };
            _statusBoard.Publish(connected);
            await _feedPump.RunAsync(gateway, cancellationToken);
        }
        finally
        {
            _holder.ClearCurrent();
        }
    }
}
