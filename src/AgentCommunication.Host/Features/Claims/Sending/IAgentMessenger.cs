using AgentCommunication.Domain.Messages;
using AgentCommunication.Telegram;

namespace AgentCommunication.Host.Features.Claims.Sending;

/// <summary>Надсилає від імені чату й одразу запам'ятовує, чиє це повідомлення.</summary>
internal interface IAgentMessenger
{
    public ValueTask<GroupMessage> SendAsync(AgentPost post, CancellationToken cancellationToken);

    /// <summary>Те саме для відповіді в темі: понад межу X45 — помилка DialogFinished, і нічого не надіслано.</summary>
    public ValueTask<GroupMessage> SendReplyAsync(AgentPost post, CancellationToken cancellationToken);

    /// <summary>
    /// Повідомлення самої утиліти, а не чату: у журналі надісланого його немає. У черзі групи перечитує історію й перевіряє
    /// умову вже за нею; не потрібне — нічого не надсилає. Не вдалося перечитати — помилка, а умову не викликано.
    /// </summary>
    public ValueTask SendNoticeAsync(OutgoingMessage notice, Func<bool> isNeeded, CancellationToken cancellationToken);

    /// <summary>Після цього відомо, чиї всі надіслані досі повідомлення групи.</summary>
    public ValueTask WaitForSendingAsync(long groupId, CancellationToken cancellationToken);
}
