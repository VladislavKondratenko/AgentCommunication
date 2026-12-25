using AgentCommunication.Domain.Connection;
using AgentCommunication.Telegram.Gateway;
using AgentCommunication.Telegram.Notices;
using AgentCommunication.Telegram.Secrets;

namespace AgentCommunication.Telegram.Connection;

internal sealed class LoginStorage : ILoginStorage
{
    private readonly ISavedLogin _savedLogin;
    private readonly IConnectionRunner _runner;
    private readonly IStatusBoard _statusBoard;
    private readonly IGatewayHolder _holder;

    public LoginStorage(
        ISavedLogin savedLogin, IConnectionRunner runner, IStatusBoard statusBoard, IGatewayHolder holder)
    {
        _savedLogin = savedLogin;
        _runner = runner;
        _statusBoard = statusBoard;
        _holder = holder;
    }

    // Локальний вхід зникає завжди; якщо Telegram про це не дізнався, людина має завершити сеанс сама.
    public async ValueTask<Notice?> RemoveSessionAsync()
    {
        bool hadSession = _savedLogin.HasSession;
        bool isClosed = await TryCloseInTelegramAsync();
        await _runner.StopAsync();
        UpdateSavedLogin(_savedLogin.DeleteSession);
        return hadSession && isClosed is false ? new() { Code = NoticeCode.SessionNotClosed } : null;
    }

    public void SaveKey(ApiKey key)
    {
        UpdateSavedLogin(() => _savedLogin.WriteKey(key));
    }

    private async ValueTask<bool> TryCloseInTelegramAsync()
    {
        ITelegramGateway? gateway = _holder.Current;
        if (gateway is null)
        {
            return false;
        }

        try
        {
            // Довше за власну межу часу з'єднання цей запит не триває.
            await gateway.CloseSessionAsync(CancellationToken.None);
            return true;
        }
        catch (Exception exception)
        {
            // Хай що сталося в Telegram, локальну сесію далі треба видалити.
            return exception is GatewayException { Failure: GatewayFailure.Revoked };
        }
    }

    // З'єднання вже зупинено: без цього стан лишився б «підключено».
    private void UpdateSavedLogin(Action change)
    {
        try
        {
            change();
        }
        catch (GatewayException exception)
        {
            StatusSnapshot failed = new() { State = ConnectionState.Failed, Notice = exception.Notice };
            _statusBoard.Publish(failed);
            throw;
        }
    }
}
