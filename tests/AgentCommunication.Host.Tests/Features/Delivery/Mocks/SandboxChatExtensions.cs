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
        SessionLink link = new() { Address = sessionId, Token = "token" };
        AgentSession session = HostSandbox.BuildSession(sessionId) with { Link = link };
        return sandbox.Agents.ReadNewMessagesAsync(session, cancellationToken);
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
}
