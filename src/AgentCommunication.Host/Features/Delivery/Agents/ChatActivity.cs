using AgentCommunication.Domain.Errors;
using AgentCommunication.Domain.Projects;
using AgentCommunication.Host.Features.Claims;
using AgentCommunication.Host.Features.Delivery.Inbox;
using AgentCommunication.Protocol.Agents;
using Microsoft.Extensions.Logging;

namespace AgentCommunication.Host.Features.Delivery.Agents;

internal sealed class ChatActivity : IChatActivity
{
    // Під час роботи чат звертається лише з новим запитом або зміною файлу, тож кілька хвилин тиші — ще не кінець роботи.
    private static readonly TimeSpan RecentPeriod = TimeSpan.FromMinutes(15);

    private readonly Lock _lock = new();

    // Лише в пам'яті: після перезапуску процесу «нещодавно» починається заново, а писати на диск із кожним хуком задорого.
    private readonly Dictionary<AgentChat, DateTimeOffset> _lastSeen = [];

    private readonly IReachableChats _reachableChats;
    private readonly IChatInbox _inbox;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<ChatActivity> _logger;

    private bool _isStateBroken;

    public ChatActivity(
        IReachableChats reachableChats, IChatInbox inbox, TimeProvider timeProvider, ILogger<ChatActivity> logger)
    {
        _reachableChats = reachableChats;
        _inbox = inbox;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public void AddSighting(AgentChat chat, SessionLink? link)
    {
        _reachableChats.UpdateLink(chat, link);
        DateTimeOffset now = _timeProvider.GetUtcNow();
        lock (_lock)
        {
            RemoveOutdated(now);
            _lastSeen[chat] = now;
        }
    }

    public ProjectSummary FillChats(ProjectSummary project)
    {
        DateTimeOffset now = _timeProvider.GetUtcNow();
        IReadOnlyList<DateTimeOffset> recent = GetRecentTimes(project.GroupId, now);
        TimeSpan sinceLast = recent.Count == 0 ? TimeSpan.Zero : now - recent.Max();
        return project with
        {
            ReachableChatCount = _reachableChats.CountChats(project.GroupId),
            RecentChatCount = recent.Count,
            MinutesSinceRecentChat = (int)sinceLast.TotalMinutes,
            Orchestrator = FindOrchestratorState(project.GroupId),
        };
    }

    // Файл стану доставки не потрібен для переліку проєктів: пошкоджений, він не має ховати їх у вікні.
    private OrchestratorState FindOrchestratorState(long groupId)
    {
        try
        {
            OrchestratorState state = FindOrchestratorStateCore(groupId);
            SetStateFailure(null);
            return state;
        }
        catch (DomainException exception)
        {
            SetStateFailure(exception);
            return OrchestratorState.None;
        }
    }

    // Вікно питає про проєкти знову й знову, а запису про збій досить одного.
    private void SetStateFailure(DomainException? failure)
    {
        lock (_lock)
        {
            if (failure is not null && _isStateBroken is false)
            {
                _logger.LogError(failure, "Стан доставки не читається: вікно не покаже оркестраторів");
            }

            _isStateBroken = failure is not null;
        }
    }

    private OrchestratorState FindOrchestratorStateCore(long groupId)
    {
        AgentChat? orchestrator = _inbox.FindOrchestrator(groupId);
        if (orchestrator is null)
        {
            return OrchestratorState.None;
        }

        return _reachableChats.IsReachable(orchestrator) ? OrchestratorState.Reachable : OrchestratorState.Unreachable;
    }

    private IReadOnlyList<DateTimeOffset> GetRecentTimes(long groupId, DateTimeOffset now)
    {
        lock (_lock)
        {
            RemoveOutdated(now);
            return
            [
                .. _lastSeen
                    .Where(x => x.Key.GroupId == groupId && _reachableChats.IsReachable(x.Key) is false)
                    .Select(x => x.Value),
            ];
        }
    }

    private void RemoveOutdated(DateTimeOffset now)
    {
        IReadOnlyList<AgentChat> outdated = [.. _lastSeen.Where(x => now - x.Value >= RecentPeriod).Select(x => x.Key)];
        foreach (AgentChat chat in outdated)
        {
            _lastSeen.Remove(chat);
        }
    }
}
