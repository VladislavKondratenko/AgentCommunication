using AgentCommunication.Domain.Messages;

namespace AgentCommunication.Host.Features.Claims.Sending;

/// <summary>Надсилає від імені чату й одразу запам'ятовує, чиє це повідомлення.</summary>
internal interface IAgentMessenger
{
    public ValueTask<GroupMessage> SendAsync(AgentPost post, CancellationToken cancellationToken);

    /// <summary>Те саме для відповіді в темі: понад межу X45 — помилка DialogFinished, і нічого не надіслано.</summary>
    public ValueTask<GroupMessage> SendReplyAsync(AgentPost post, CancellationToken cancellationToken);

    /// <summary>Після цього відомо, чиї всі надіслані досі повідомлення групи.</summary>
    public ValueTask WaitForSendingAsync(long groupId, CancellationToken cancellationToken);
}
