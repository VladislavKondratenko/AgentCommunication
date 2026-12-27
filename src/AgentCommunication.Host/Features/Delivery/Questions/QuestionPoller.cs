using AgentCommunication.Domain.Errors;
using Microsoft.Extensions.Logging;

namespace AgentCommunication.Host.Features.Delivery.Questions;

internal sealed class QuestionPoller : IQuestionPoller
{
    private readonly IOpenQuestionFinder _finder;
    private readonly IReactionReceiver _receiver;
    private readonly IQuestionSchedule _schedule;
    private readonly ILogger<QuestionPoller> _logger;

    public QuestionPoller(
        IOpenQuestionFinder finder,
        IReactionReceiver receiver,
        IQuestionSchedule schedule,
        ILogger<QuestionPoller> logger)
    {
        _finder = finder;
        _receiver = receiver;
        _schedule = schedule;
        _logger = logger;
    }

    public async ValueTask CheckQuestionsAsync(CancellationToken cancellationToken)
    {
        IReadOnlyList<IGrouping<long, OpenQuestion>> groups =
            [.. _finder.FindQuestions().GroupBy(x => x.Message.GroupId)];
        IReadOnlyList<long> groupIds = [.. groups.Select(x => x.Key)];
        _schedule.RemoveOtherGroups(groupIds);

        foreach (IGrouping<long, OpenQuestion> group in groups.Where(x => _schedule.IsDue(x.Key)))
        {
            await TryReceiveAsync(group, cancellationToken);
        }
    }

    private async ValueTask TryReceiveAsync(
        IGrouping<long, OpenQuestion> group, CancellationToken cancellationToken)
    {
        long groupId = group.Key;
        try
        {
            await _receiver.LoadReactionsAsync(groupId, [.. group], cancellationToken);
        }
        catch (Exception exception) when (cancellationToken.IsCancellationRequested is false)
        {
            SetFailed(groupId, exception);
            return;
        }

        if (_schedule.IsFailing(groupId))
        {
            _logger.LogInformation("Реакції на запитання групи {GroupId} знову читаються", groupId);
        }

        _schedule.ResetFailures(groupId);
    }

    // Журнал отримує лише перехід до збою, як і синхронізація груп.
    private void SetFailed(long groupId, Exception exception)
    {
        if (_schedule.IsFailing(groupId) is false)
        {
            _logger.LogError(exception, "Не вдалося прочитати реакції в групі {GroupId}, повторюємо з паузами", groupId);
        }

        _schedule.SetFailed(groupId);
        if (exception is DomainException { RetryAfter: TimeSpan floodWait })
        {
            _schedule.SetFloodWait(floodWait);
        }
    }
}
