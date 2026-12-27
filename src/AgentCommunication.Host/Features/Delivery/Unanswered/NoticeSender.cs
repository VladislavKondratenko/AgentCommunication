using System.Globalization;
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

    public async ValueTask TrySendAsync(GroupMessage task, CancellationToken cancellationToken)
    {
        try
        {
            await SendCoreAsync(task, cancellationToken);
        }
        catch (Exception exception) when (cancellationToken.IsCancellationRequested is false)
        {
            _logger.LogWarning(
                exception, "Не вдалося написати, що на задачу {MessageId} групи {GroupId} не відповіли", task.Id, task.GroupId);
        }
    }

    private async ValueTask SendCoreAsync(GroupMessage task, CancellationToken cancellationToken)
    {
        // Мову людина могла змінити у вікні вже після запуску процесу.
        CultureInfo.CurrentUICulture = _language.Culture;
        OutgoingMessage notice = new()
        {
            GroupId = task.GroupId,
            Text = _textBuilder.BuildText(task),
            ReplyToId = task.Id,
        };
        await _messenger.SendNoticeAsync(notice, () => _reader.IsUnanswered(task), cancellationToken);
    }
}
