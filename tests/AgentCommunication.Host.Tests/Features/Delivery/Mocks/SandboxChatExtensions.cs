using AgentCommunication.Domain.Messages;
using AgentCommunication.Host.Features.Claims;
using AgentCommunication.Host.Features.Delivery.Inbox;
using AgentCommunication.Host.Features.Delivery.Wake;
using AgentCommunication.Host.Tests.Features.Claims.Mocks;
using AgentCommunication.Protocol.Agents;

namespace AgentCommunication.Host.Tests.Features.Delivery.Mocks;

/// <summary>Чати з каналом: звертаються до утиліти й отримують сигнали.</summary>
internal static class SandboxChatExtensions
{
    /// <summary>Чат звертається й читає непрочитане; адреса його каналу — ідентифікатор чату.</summary>
    public static ValueTask<IReadOnlyList<InboxMessage>> OpenChatAsync(
        this HostSandbox sandbox, string sessionId, CancellationToken cancellationToken)
    {
        AgentSession session = BuildLinkedSession(sessionId);
        return sandbox.Agents.ReadNewMessagesAsync(session, cancellationToken);
    }

    /// <summary>Чат стає досяжним, нічого не читаючи.</summary>
    public static async ValueTask OpenChannelAsync(
        this HostSandbox sandbox, string sessionId, CancellationToken cancellationToken)
    {
        AgentSession session = BuildLinkedSession(sessionId);
        await sandbox.Agents.GetOwnClaimsAsync(session, cancellationToken);
    }

    /// <summary>Чат із каналом стає оркестратором; роль в іншого чату на зв'язку — відмова.</summary>
    public static ValueTask SetOrchestratorAsync(this HostSandbox sandbox, string sessionId, CancellationToken cancellationToken)
    {
        OrchestratorRequest request = BuildRequest(sessionId);
        return sandbox.Agents.SetOrchestratorAsync(request, cancellationToken);
    }

    public static ValueTask ReplaceOrchestratorAsync(
        this HostSandbox sandbox, string sessionId, CancellationToken cancellationToken)
    {
        OrchestratorRequest request = BuildRequest(sessionId) with { IsReplacing = true };
        return sandbox.Agents.SetOrchestratorAsync(request, cancellationToken);
    }

    /// <summary>Канал чату закрито: утиліта дізнається про це з другої поспіль перевірки каналів.</summary>
    public static async ValueTask CloseChatAsync(
        this HostSandbox sandbox, string sessionId, CancellationToken cancellationToken)
    {
        sandbox.Messenger.ClosedAddresses.Add(sessionId);
        IChatWaker waker = sandbox.GetService<IChatWaker>();
        await waker.RemoveClosedChatsAsync(cancellationToken);
        await waker.RemoveClosedChatsAsync(cancellationToken);
    }

    public static async ValueTask<GroupMessage> PublishAsync(
        this HostSandbox sandbox, GroupMessage message)
    {
        await sandbox.PublishAsync(message, CancellationToken.None);
        return message;
    }

    /// <summary>Чат відповідає в групі; повертає надіслане вже після того, як його розкладено по скриньках.</summary>
    public static async ValueTask<GroupMessage> SendReplyAsync(
        this HostSandbox sandbox, string sessionId, long messageId)
    {
        List<GroupMessage> sent = [];
        sandbox.Group.AfterPublished = sent.Add;
        ReplyRequest request = new()
        {
            Session = BuildLinkedSession(sessionId),
            MessageId = messageId,
            Text = "Беру лише вхід",
        };
        await sandbox.Agents.SendReplyAsync(request, CancellationToken.None);
        return await sandbox.PublishAsync(sent[0]);
    }

    public static ValueTask SendSignalsAsync(this HostSandbox sandbox, CancellationToken cancellationToken)
    {
        return sandbox.GetService<IChatWaker>().SendSignalsAsync(cancellationToken);
    }

    /// <summary>Читає скриньку, доки фоновий цикл щось до неї не покладе.</summary>
    public static async ValueTask<IReadOnlyList<InboxMessage>> WaitMessagesAsync(this HostSandbox sandbox, AgentChat chat)
    {
        TimeSpan timeout = TimeSpan.FromSeconds(10);
        TimeSpan pause = TimeSpan.FromMilliseconds(10);
        IChatInbox inbox = sandbox.GetService<IChatInbox>();
        using CancellationTokenSource cancellation = new(timeout);
        IReadOnlyList<InboxMessage> received = [];
        while (received.Count == 0)
        {
            await Task.Delay(pause, cancellation.Token);
            received = await inbox.ReadAsync(chat, cancellation.Token);
        }

        return received;
    }

    private static OrchestratorRequest BuildRequest(string sessionId)
    {
        return new() { Session = BuildLinkedSession(sessionId), IsReplacing = false };
    }

    private static AgentSession BuildLinkedSession(string sessionId)
    {
        SessionLink link = new() { Address = sessionId, Token = "token" };
        return HostSandbox.BuildSession(sessionId) with { Link = link };
    }
}
