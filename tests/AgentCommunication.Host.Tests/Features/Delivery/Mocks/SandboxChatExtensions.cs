using AgentCommunication.Domain.Messages;
using AgentCommunication.Host.Features.Claims;
using AgentCommunication.Host.Features.Delivery.Inbox;
using AgentCommunication.Host.Features.Delivery.Questions;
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
    public static ValueTask<GroupMessage> SendReplyAsync(
        this HostSandbox sandbox, string sessionId, long messageId)
    {
        ReplyRequest request = BuildReply(sessionId, messageId);
        return SendAndPublishAsync(sandbox, request);
    }

    /// <summary>Те саме для заключного підтвердження домовленості.</summary>
    public static ValueTask<GroupMessage> SendAgreementAsync(
        this HostSandbox sandbox, string sessionId, long messageId)
    {
        ReplyRequest request = BuildReply(sessionId, messageId) with { IsAgreement = true };
        return SendAndPublishAsync(sandbox, request);
    }

    /// <summary>Чат питає власника; повертає запитання з групи.</summary>
    public static ValueTask<GroupMessage> SendQuestionAsync(
        this HostSandbox sandbox, string sessionId, long messageId)
    {
        ReplyRequest request = BuildReply(sessionId, messageId) with { IsQuestion = true };
        return SendAndPublishAsync(sandbox, request);
    }

    /// <summary>Один прохід фонового циклу по відкритих запитаннях.</summary>
    public static ValueTask CheckQuestionsAsync(this HostSandbox sandbox, CancellationToken cancellationToken)
    {
        return sandbox.GetService<IQuestionPoller>().CheckQuestionsAsync(cancellationToken);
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

    private static ReplyRequest BuildReply(string sessionId, long messageId)
    {
        return new()
        {
            Session = BuildLinkedSession(sessionId),
            MessageId = messageId,
            Text = "Беру лише вхід",
        };
    }

    private static async ValueTask<GroupMessage> SendAndPublishAsync(HostSandbox sandbox, ReplyRequest request)
    {
        List<GroupMessage> sent = [];
        sandbox.Group.AfterPublished = sent.Add;
        await sandbox.Agents.SendReplyAsync(request, CancellationToken.None);
        return await sandbox.PublishAsync(sent[0]);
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
