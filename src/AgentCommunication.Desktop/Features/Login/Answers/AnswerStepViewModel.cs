using AgentCommunication.Desktop.Features.Shared.Hosting;
using AgentCommunication.Domain.Connection;
using AgentCommunication.Protocol.Window;

namespace AgentCommunication.Desktop.Features.Login.Answers;

/// <summary>Крок з одним полем: номер, код або пароль 2FA.</summary>
internal sealed class AnswerStepViewModel : LoginStepViewModel
{
    private readonly LoginAnswerKind _kind;
    private readonly IWindowHost _host;
    private readonly IHostMonitor _monitor;
    private readonly ILoginAnswerParser _parser;
    private readonly ILoginEntrySelector _entrySelector;

    private string _answer = string.Empty;

    public AnswerStepViewModel(
        LoginAnswerKind kind,
        IWindowHost host,
        IHostMonitor monitor,
        IHostActionRunner runner,
        ILoginAnswerParser parser,
        ILoginEntrySelector entrySelector)
        : base(runner)
    {
        _kind = kind;
        _host = host;
        _monitor = monitor;
        _parser = parser;
        _entrySelector = entrySelector;
        SubmitCommand = new(SubmitAsync);
        ReturnCommand = new(ReturnAsync);
    }

    public AnswerStepText Text => AnswerStepTexts.Build(_kind);
    public bool IsSecret => _kind == LoginAnswerKind.Password;
    public AsyncCommand SubmitCommand { get; }
    public AsyncCommand ReturnCommand { get; }

    public string Answer
    {
        get => _answer;
        set => SetProperty(ref _answer, value);
    }

    private async ValueTask SubmitAsync(CancellationToken cancellationToken)
    {
        LoginAnswer? answer = _parser.Parse(_kind, Answer);
        if (answer is null)
        {
            ReportActionError(Text.InvalidText);
            return;
        }

        bool isSent = await RunAsync(token => _host.SubmitLoginAnswerAsync(answer, token), cancellationToken);
        Answer = string.Empty;

        if (isSent)
        {
            await _monitor.FetchAsync(cancellationToken);
        }
    }

    private async ValueTask ReturnAsync(CancellationToken cancellationToken)
    {
        Answer = string.Empty;

        // Номер ще не надіслано, а процес і далі чекає на QR-код: досить повернути екран.
        if (_entrySelector.Entry == LoginEntry.Phone)
        {
            _entrySelector.Reset();
            return;
        }

        bool isReset = await RunAsync(_host.ResetLoginAsync, cancellationToken);
        if (isReset)
        {
            await _monitor.FetchAsync(cancellationToken);
        }
    }
}
