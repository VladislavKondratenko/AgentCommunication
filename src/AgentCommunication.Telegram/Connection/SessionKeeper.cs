using AgentCommunication.Telegram.Notices;
using AgentCommunication.Telegram.Secrets;
using Microsoft.Extensions.Logging;

namespace AgentCommunication.Telegram.Connection;

/// <summary>
/// Приймає сесію від бібліотеки. На диск вона йде лише після входу й лише доки з'єднання чинне: запізнілий запис
/// скасованого входу інакше затер би нову сесію.
/// </summary>
internal sealed class SessionKeeper
{
    private readonly ISavedLogin _savedLogin;
    private readonly IStatusBoard _statusBoard;
    private readonly ILogger _logger;
    private readonly Lock _saveLock = new();
    private byte[]? _latest;
    private bool _isSaving;

    public SessionKeeper(ISavedLogin savedLogin, IStatusBoard statusBoard, ILogger logger)
    {
        _savedLogin = savedLogin;
        _statusBoard = statusBoard;
        _logger = logger;
    }

    public void AcceptSession(byte[] session)
    {
        lock (_saveLock)
        {
            _latest = session;
            if (_isSaving)
            {
                SaveLatest();
            }
        }
    }

    public void StartSaving()
    {
        lock (_saveLock)
        {
            _isSaving = true;
            SaveLatest();
        }
    }

    public void StopSaving()
    {
        lock (_saveLock)
        {
            _isSaving = false;
        }
    }

    private void SaveLatest()
    {
        if (_latest is null)
        {
            return;
        }

        try
        {
            _savedLogin.WriteSession(_latest);
            _statusBoard.SetSavingNotice(null);
        }
        catch (Exception exception)
        {
            // З'єднання й далі працює, а бібліотека такий виняток мовчки проковтнула б: кажемо людині й журналу.
            _logger.LogError(exception, "Не вдалося зберегти сесію Telegram: після перезапуску потрібен буде новий вхід");
            Notice notSaved = new() { Code = NoticeCode.SessionNotSaved };
            _statusBoard.SetSavingNotice(notSaved);
        }
    }
}
