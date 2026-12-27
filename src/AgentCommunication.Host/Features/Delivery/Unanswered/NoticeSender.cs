using System.Globalization;
using AgentCommunication.Domain.Errors;
using AgentCommunication.Domain.Messages;
using AgentCommunication.Host.Features.Claims.Sending;
using AgentCommunication.Protocol.Languages;
using AgentCommunication.Telegram;
using Microsoft.Extensions.Logging;

namespace AgentCommunication.Host.Features.Delivery.Unanswered;

internal sealed class NoticeSender : INoticeSender
{
    private readonly IUnansweredTaskReader _reader;
    private readonly INoticeTextBuilder _textBuilder;
    private readonly IAgentMessenger _messenger;
    private readonly ILanguagePreference _language;
    private readonly ILogger<NoticeSender> _logger;
    private readonly HashSet<long> _failingGroupIds = [];

    public NoticeSender(
        IUnansweredTaskReader reader,
        INoticeTextBuilder textBuilder,
        IAgentMessenger messenger,
        ILanguagePreference language,
        ILogger<NoticeSender> logger)
    {
        _reader = reader;
        _textBuilder = textBuilder;
        _messenger = messenger;
        _language = language;
        _logger = logger;
    }

    public async ValueTask<bool> TrySendAsync(GroupMessage task, CancellationToken cancellationToken)
    {
        // Умову викликають лише після вдалого читання, безпосередньо перед надсиланням.
        bool wasNeeded = false;
        Exception? failure = await FindFailureAsync(task, CheckNeeded, cancellationToken);

        // NotConnected межа повертає лише тоді, коли повідомлення точно не пішло; невідомий результат — DeliveryUnknown.
        bool isAttempted = wasNeeded && failure is not DomainException { Code: ErrorCode.NotConnected };
        if (failure is null || isAttempted)
        {
            _failingGroupIds.Remove(task.GroupId);
        }

        if (failure is not null)
        {
            WriteFailure(task, failure, isAttempted);
        }

        return isAttempted;

        bool CheckNeeded()
        {
            wasNeeded = _reader.IsUnanswered(task);
            return wasNeeded;
        }
    }

    private async ValueTask<Exception?> FindFailureAsync(
        GroupMessage task, Func<bool> isNeeded, CancellationToken cancellationToken)
    {
        try
        {
            await SendCoreAsync(task, isNeeded, cancellationToken);
            return null;
        }
        catch (Exception exception) when (cancellationToken.IsCancellationRequested is false)
        {
            return exception;
        }
    }

    private async ValueTask SendCoreAsync(GroupMessage task, Func<bool> isNeeded, CancellationToken cancellationToken)
    {
        // Мову людина могла змінити у вікні вже після запуску процесу.
        CultureInfo.CurrentUICulture = _language.Culture;
        OutgoingMessage notice = new()
        {
            GroupId = task.GroupId,
            Text = _textBuilder.BuildText(task),
            ReplyToId = task.Id,
        };
        await _messenger.SendNoticeAsync(notice, isNeeded, cancellationToken);
    }

    // Невитрачена спроба повторюється кожні 30 секунд, тож у журнал іде лише перша невдача групи поспіль.
    private void WriteFailure(GroupMessage task, Exception failure, bool isAttempted)
    {
        if (isAttempted is false && _failingGroupIds.Add(task.GroupId) is false)
        {
            return;
        }

        _logger.LogWarning(
            failure, "Не вдалося написати, що на задачу {MessageId} групи {GroupId} не відповіли", task.Id, task.GroupId);
    }
}
