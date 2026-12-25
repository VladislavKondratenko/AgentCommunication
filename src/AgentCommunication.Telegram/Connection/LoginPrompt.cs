using AgentCommunication.Domain.Connection;
using AgentCommunication.Telegram.Notices;

namespace AgentCommunication.Telegram.Connection;

internal sealed class LoginPrompt : ILoginPrompt
{
    private readonly IStatusBoard _statusBoard;
    private readonly Lock _stateLock = new();
    private TaskCompletionSource<string>? _pending;
    private LoginAnswerKind _lastKind;

    public LoginPrompt(IStatusBoard statusBoard)
    {
        _statusBoard = statusBoard;
    }

    public string WaitForAnswer(LoginAnswerKind kind, CancellationToken cancellationToken)
    {
        TaskCompletionSource<string> pending = new(TaskCreationOptions.RunContinuationsAsynchronously);
        lock (_stateLock)
        {
            // Під замком: запізніле питання скасованої спроби інакше з'явилося б після Reset.
            cancellationToken.ThrowIfCancellationRequested();

            // Те саме питання вдруге поспіль означає, що Telegram не прийняв попередньої відповіді.
            Notice? notice = kind == _lastKind ? BuildRefusal(kind) : null;
            _lastKind = kind;
            _pending = pending;
            PublishQuestion(kind, notice);
        }

        return pending.Task.WaitAsync(cancellationToken).GetAwaiter().GetResult();
    }

    public bool TryAcceptAnswer(LoginAnswer answer)
    {
        lock (_stateLock)
        {
            if (_pending is null || _lastKind != answer.Kind)
            {
                return false;
            }

            StatusSnapshot checking = new() { State = ConnectionState.Connecting };
            _statusBoard.Publish(checking);
            _pending.SetResult(answer.Value);
            _pending = null;
            return true;
        }
    }

    public void Reset()
    {
        lock (_stateLock)
        {
            _pending = null;
            _lastKind = LoginAnswerKind.None;
        }
    }

    private static Notice BuildRefusal(LoginAnswerKind kind) =>
        new() { Code = kind == LoginAnswerKind.Password ? NoticeCode.PasswordWrong : NoticeCode.CodeWrong };

    private void PublishQuestion(LoginAnswerKind kind, Notice? notice)
    {
        ConnectionState state = kind == LoginAnswerKind.Password
            ? ConnectionState.WaitingForPassword
            : ConnectionState.WaitingForCode;
        StatusSnapshot question = new() { State = state, Notice = notice };
        _statusBoard.Publish(question);
    }
}
