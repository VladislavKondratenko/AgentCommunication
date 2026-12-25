using AgentCommunication.Domain.Connection;
using AgentCommunication.Domain.Errors;
using AgentCommunication.Telegram.Gateway;
using AgentCommunication.Telegram.Notices;
using AgentCommunication.Telegram.Resources;
using AgentCommunication.Telegram.Secrets;

namespace AgentCommunication.Telegram.Connection;

internal sealed class TelegramConnection : ITelegramConnection, IAsyncDisposable
{
    private readonly ISavedLogin _savedLogin;
    private readonly IConnectionRunner _runner;
    private readonly ILoginPrompt _prompt;
    private readonly IStatusBoard _statusBoard;
    private readonly ILoginStorage _loginStorage;
    private readonly SemaphoreSlim _commandOrder = new(1);

    public TelegramConnection(
        ISavedLogin savedLogin,
        IConnectionRunner runner,
        ILoginPrompt prompt,
        IStatusBoard statusBoard,
        ILoginStorage loginStorage)
    {
        _savedLogin = savedLogin;
        _runner = runner;
        _prompt = prompt;
        _statusBoard = statusBoard;
        _loginStorage = loginStorage;
    }

    public ConnectionStatus Status => _statusBoard.BuildStatus();

    public ValueTask ResumeAsync(CancellationToken cancellationToken) =>
        RunInOrderAsync(() => ResumeCoreAsync(null), cancellationToken);
    public ValueTask ResetLoginAsync(CancellationToken cancellationToken) =>
        RunInOrderAsync(ReplaceLoginAsync, cancellationToken);
    public ValueTask CloseSessionAsync(CancellationToken cancellationToken) =>
        RunInOrderAsync(CloseSessionCoreAsync, cancellationToken);

    public ValueTask StartLoginAsync(ApiKey key, CancellationToken cancellationToken)
    {
        ApiKey normalizedKey = LoginInputRules.NormalizeKey(key);
        return RunInOrderAsync(() => StartLoginCoreAsync(normalizedKey), cancellationToken);
    }

    public ValueTask SubmitAnswerAsync(LoginAnswer answer, CancellationToken cancellationToken)
    {
        LoginAnswer normalizedAnswer = LoginInputRules.NormalizeAnswer(answer);
        return RunInOrderAsync(() => SubmitAnswerCoreAsync(normalizedAnswer), cancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        await _runner.StopAsync();
    }

    // Токен скасовує лише очікування черги. Почата команда доходить до кінця: людина могла закрити вікно посеред виходу.
    private async ValueTask RunInOrderAsync(Func<ValueTask> command, CancellationToken cancellationToken)
    {
        await _commandOrder.WaitAsync(cancellationToken);
        try
        {
            await command();
        }
        catch (GatewayException exception)
        {
            throw GatewayErrors.ConvertToDomain(exception);
        }
        finally
        {
            _commandOrder.Release();
        }
    }

    private async ValueTask ResumeCoreAsync(Notice? notice)
    {
        try
        {
            ApiKey? key = _savedLogin.ReadKey();
            if (key is null)
            {
                StatusSnapshot noKey = new() { State = ConnectionState.NoKey, Notice = notice };
                _statusBoard.Publish(noKey);
                return;
            }

            ConnectionMode mode = _savedLogin.HasSession ? ConnectionMode.Resume : ConnectionMode.QrLogin;
            await StartPlanAsync(key, mode, notice);
        }
        catch (GatewayException exception)
        {
            // Відновлення запускає сам процес: пояснення людина побачить у стані, а не у відповіді на команду.
            StatusSnapshot failed = new() { State = ConnectionState.Failed, Notice = exception.Notice };
            _statusBoard.Publish(failed);
        }
    }

    // Спершу вихід, потім ключ: навіть нечитний ключ не має завадити людині вийти.
    private async ValueTask CloseSessionCoreAsync()
    {
        Notice? notice = await _loginStorage.RemoveSessionAsync();
        await ResumeCoreAsync(notice);
    }

    private async ValueTask StartLoginCoreAsync(ApiKey key)
    {
        Notice? notice = await _loginStorage.RemoveSessionAsync();
        _loginStorage.SaveKey(key);
        await StartPlanAsync(key, ConnectionMode.QrLogin, notice);
    }

    private async ValueTask ReplaceLoginAsync()
    {
        ApiKey key = RequireKey();
        Notice? notice = await _loginStorage.RemoveSessionAsync();
        await StartPlanAsync(key, ConnectionMode.QrLogin, notice);
    }

    private async ValueTask SubmitAnswerCoreAsync(LoginAnswer answer)
    {
        if (answer.Kind == LoginAnswerKind.Phone)
        {
            await StartPhoneLoginAsync(answer.Value);
        }
        else if (_prompt.TryAcceptAnswer(answer) is false)
        {
            throw new DomainException(ErrorCode.InvalidInput, Texts.AnswerNotExpected);
        }
    }

    private async ValueTask StartPhoneLoginAsync(string phone)
    {
        ApiKey key = RequireKey();
        if (_savedLogin.HasSession)
        {
            throw new DomainException(ErrorCode.InvalidInput, Texts.AlreadyLoggedIn);
        }

        ConnectionPlan plan = new() { Key = key, Mode = ConnectionMode.PhoneLogin, Phone = phone };
        _statusBoard.SetKey(key);
        await _runner.StartAsync(plan);
    }

    private async ValueTask StartPlanAsync(ApiKey key, ConnectionMode mode, Notice? notice)
    {
        ConnectionPlan plan = new() { Key = key, Mode = mode, Notice = notice };
        _statusBoard.SetKey(key);
        await _runner.StartAsync(plan);
    }

    private ApiKey RequireKey() =>
        _savedLogin.ReadKey() ?? throw new DomainException(ErrorCode.InvalidInput, Texts.KeyMissing);
}
