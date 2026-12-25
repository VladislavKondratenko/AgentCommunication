using System.Globalization;
using AgentCommunication.Host.Features.Delivery.Inbox;
using AgentCommunication.Host.Resources;
using AgentCommunication.Protocol.Languages;
using Microsoft.Extensions.Logging;

namespace AgentCommunication.Host.Features.Delivery.Wake;

internal sealed class ChatWaker : IChatWaker
{
    private const string IdSeparator = ", ";

    // Лише в пам'яті: ключ містить токен каналу, а після перезапуску каналів усе одно ще немає.
    private readonly HashSet<SignaledLetter> _signaled = [];
    private readonly IChatInbox _inbox;
    private readonly IReachableChats _reachableChats;
    private readonly ISessionMessenger _messenger;
    private readonly ILanguagePreference _language;
    private readonly ILogger<ChatWaker> _logger;

    public ChatWaker(
        IChatInbox inbox,
        IReachableChats reachableChats,
        ISessionMessenger messenger,
        ILanguagePreference language,
        ILogger<ChatWaker> logger)
    {
        _inbox = inbox;
        _reachableChats = reachableChats;
        _messenger = messenger;
        _language = language;
        _logger = logger;
    }

    public async ValueTask SendSignalsAsync(CancellationToken cancellationToken)
    {
        await _inbox.AssignTasksAsync(cancellationToken);
        IReadOnlyList<Letter> letters = _inbox.GetUnreadLetters();
        _signaled.RemoveWhere(x => letters.Any(letter => IsAbout(x, letter)) is false);

        // Мову людина могла змінити у вікні вже після запуску процесу.
        CultureInfo.CurrentUICulture = _language.Culture;
        IReadOnlyList<WakeSignal> signals = BuildSignals(letters);
        IEnumerable<Task<bool>> sending = signals.Select(x => SendAsync(x, cancellationToken).AsTask());
        bool[] outcomes = await Task.WhenAll(sending);

        foreach ((WakeSignal signal, bool isSent) in signals.Zip(outcomes))
        {
            SaveOutcome(signal, isSent);
        }
    }

    public async ValueTask RemoveClosedChatsAsync(CancellationToken cancellationToken)
    {
        IReadOnlyList<ReachableChat> chats = _reachableChats.GetAll();
        IEnumerable<Task<bool>> checking = chats.Select(x => _messenger.IsAliveAsync(x.Link, cancellationToken).AsTask());
        bool[] outcomes = await Task.WhenAll(checking);

        foreach ((ReachableChat chat, bool isAlive) in chats.Zip(outcomes))
        {
            if (isAlive is false)
            {
                RemoveChat(chat);
            }
        }
    }

    private static bool IsAbout(SignaledLetter signaled, Letter letter)
    {
        return letter.GroupId == signaled.Chat.GroupId
            && letter.SessionId == signaled.Chat.SessionId
            && letter.Content.Message.Id == signaled.MessageId;
    }

    private static SignaledLetter BuildSignaled(ReachableChat chat, long messageId)
    {
        return new() { Chat = chat.Chat, Link = chat.Link, MessageId = messageId };
    }

    private IReadOnlyList<WakeSignal> BuildSignals(IReadOnlyList<Letter> letters)
    {
        List<WakeSignal> signals = [];
        foreach (ReachableChat chat in _reachableChats.GetAll())
        {
            IReadOnlyList<long> messageIds = FindNewMessages(letters, chat);
            if (messageIds.Count > 0)
            {
                WakeSignal signal = new() { Recipient = chat, MessageIds = messageIds };
                signals.Add(signal);
            }
        }

        return signals;
    }

    private IReadOnlyList<long> FindNewMessages(IReadOnlyList<Letter> letters, ReachableChat chat)
    {
        return
        [
            .. letters
                .Where(x => x.GroupId == chat.Chat.GroupId && x.SessionId == chat.Chat.SessionId)
                .Select(x => x.Content.Message.Id)
                .Where(x => _signaled.Contains(BuildSignaled(chat, x)) is false)
                .Distinct()
                .Order(),
        ];
    }

    // Ідентифікатори обов'язкові: Claude Code відкидає однакові повідомлення, що йдуть поспіль. Тексту групи тут немає (A5).
    private ValueTask<bool> SendAsync(WakeSignal signal, CancellationToken cancellationToken)
    {
        string messageIds = string.Join(IdSeparator, signal.MessageIds);
        string text = Texts.Format(Texts.Delivery_WakeSignal, messageIds);
        return _messenger.TrySendAsync(signal.Recipient.Link, text, cancellationToken);
    }

    private void SaveOutcome(WakeSignal signal, bool isSent)
    {
        if (isSent)
        {
            IEnumerable<SignaledLetter> sent = signal.MessageIds.Select(x => BuildSignaled(signal.Recipient, x));
            _signaled.UnionWith(sent);
        }
        else
        {
            RemoveChat(signal.Recipient);
        }
    }

    private void RemoveChat(ReachableChat chat)
    {
        _reachableChats.RemoveLink(chat);
        _logger.LogDebug("Чат групи {GroupId} недосяжний: канал прибрано", chat.Chat.GroupId);
    }
}
