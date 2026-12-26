using AgentCommunication.Host.Features.Delivery.Inbox;
using Microsoft.Extensions.Logging;

namespace AgentCommunication.Host.Features.Delivery.Handover;

internal sealed class ChatRestorer : IChatRestorer
{
    // Keychain на macOS може чекати на людину, а канал для інших чатів — ні (X55).
    private static readonly TimeSpan WaitLimit = TimeSpan.FromSeconds(3);

    private readonly IChatHandoverStore _handoverStore;
    private readonly IReachableChats _reachableChats;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<ChatRestorer> _logger;

    public ChatRestorer(
        IChatHandoverStore handoverStore,
        IReachableChats reachableChats,
        TimeProvider timeProvider,
        ILogger<ChatRestorer> logger)
    {
        _handoverStore = handoverStore;
        _reachableChats = reachableChats;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async ValueTask RestoreAsync(CancellationToken cancellationToken)
    {
        // Окремий потік: шифр синхронний. Потік фоновий, тож зупинка процесу на нього не чекає.
        Task restoring = Task.Run(() => RestoreObservedAsync(cancellationToken).AsTask(), CancellationToken.None);
        try
        {
            await restoring.WaitAsync(WaitLimit, _timeProvider, cancellationToken);
        }
        catch (Exception exception)
        {
            _logger.LogWarning("Старт більше не чекає на збережені чати: {ExceptionType}", exception.GetType());
        }
    }

    // Після ліміту завдання вже ніхто не чекає, тож виняток мусить лишитися тут.
    private async ValueTask RestoreObservedAsync(CancellationToken cancellationToken)
    {
        try
        {
            IReadOnlyList<ReachableChat> saved = await _handoverStore.LoadOnceAsync(cancellationToken);
            _reachableChats.RestoreChats(saved);
        }
        catch (Exception exception)
        {
            _logger.LogWarning("Збережені чати не відновлено: {ExceptionType}", exception.GetType());
        }
    }
}
