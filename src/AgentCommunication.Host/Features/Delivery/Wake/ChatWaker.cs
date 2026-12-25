using System.Globalization;
using AgentCommunication.Host.Features.Claims;
using AgentCommunication.Host.Features.Delivery.Inbox;
using AgentCommunication.Host.Resources;
using AgentCommunication.Protocol.Agents;
using AgentCommunication.Protocol.Languages;
using Microsoft.Extensions.Logging;

namespace AgentCommunication.Host.Features.Delivery.Wake;

internal sealed class ChatWaker : IChatWaker
{
    private const string IdSeparator = ", ";

    private readonly IChatInbox _inbox;
    private readonly IReachableChats _reachableChats;
    private readonly ISignalSchedule _schedule;
    private readonly ISessionMessenger _messenger;
    private readonly ILanguagePreference _language;
    private readonly ILogger<ChatWaker> _logger;

    public ChatWaker(
        IChatInbox inbox,
        IReachableChats reachableChats,
        ISignalSchedule schedule,
        ISessionMessenger messenger,
        ILanguagePreference language,
        ILogger<ChatWaker> logger)
    {
        _inbox = inbox;
        _reachableChats = reachableChats;
        _schedule = schedule;
        _messenger = messenger;
        _language = language;
        _logger = logger;
    }

    public async ValueTask SendSignalsAsync(CancellationToken cancellationToken)
    {
        await _inbox.AssignTasksAsync(cancellationToken);
        IReadOnlyList<ReachableChat> chats = _reachableChats.GetAll();
        _schedule.RemoveClosedChats(chats);
        IReadOnlyList<WakeSignal> signals =
        [
            .. BuildMails(chats).Select(_schedule.FindDueSignal).OfType<WakeSignal>(),
        ];

        // Мову людина могла змінити у вікні вже після запуску процесу.
        CultureInfo.CurrentUICulture = _language.Culture;
        IEnumerable<Task<bool>> sending = signals.Select(x => SendAsync(x, cancellationToken).AsTask());
        bool[] outcomes = await Task.WhenAll(sending);

        foreach ((WakeSignal signal, bool isSent) in signals.Zip(outcomes))
        {
            SaveOutcome(signal.Recipient, isSent);
            if (isSent)
            {
                _schedule.AddSent(signal);
            }
        }
    }

    public async ValueTask RemoveClosedChatsAsync(CancellationToken cancellationToken)
    {
        IReadOnlyList<ReachableChat> chats = _reachableChats.GetAll();
        IEnumerable<Task<bool>> checking = chats.Select(x => _messenger.IsAliveAsync(x.Link, cancellationToken).AsTask());
        bool[] outcomes = await Task.WhenAll(checking);

        foreach ((ReachableChat chat, bool isAlive) in chats.Zip(outcomes))
        {
            SaveOutcome(chat, isAlive);
        }
    }

    private IReadOnlyList<ChatMail> BuildMails(IReadOnlyList<ReachableChat> chats)
    {
        // Лік читань — раніше за листи: чат, що прочитає порцію між ними, має отримати сигнал про решту.
        Dictionary<AgentChat, int> readingCounts = chats.ToDictionary(x => x.Chat, x => _inbox.CountReadings(x.Chat));
        ILookup<(long GroupId, string? SessionId), Letter> letters = _inbox.GetWakingLetters()
            .ToLookup(x => (x.GroupId, x.SessionId));
        return
        [
            .. chats.Select(chat => new ChatMail
            {
                Chat = chat,
                Letters = [.. letters[(chat.Chat.GroupId, chat.Chat.SessionId)]],
                ReadingCount = readingCounts[chat.Chat],
            }),
        ];
    }

    // Ідентифікатори обов'язкові: Claude Code відкидає однакові повідомлення, що йдуть поспіль. Тексту групи тут немає (A5).
    private ValueTask<bool> SendAsync(WakeSignal signal, CancellationToken cancellationToken)
    {
        string messageIds = string.Join(IdSeparator, signal.MessageIds);
        string text = signal.RepeatNumber == 0
            ? Texts.Format(Texts.Delivery_WakeSignal, messageIds)
            : Texts.Format(Texts.Delivery_WakeReminder, messageIds, signal.RepeatNumber);
        return _messenger.TrySendAsync(signal.Recipient.Link, text, cancellationToken);
    }

    private void SaveOutcome(ReachableChat chat, bool isSuccessful)
    {
        if (isSuccessful)
        {
            _reachableChats.ResetFailures(chat);
        }
        else
        {
            _reachableChats.AddFailure(chat);
            _logger.LogDebug("Канал чату групи {GroupId} не відповів", chat.Chat.GroupId);
        }
    }
}
