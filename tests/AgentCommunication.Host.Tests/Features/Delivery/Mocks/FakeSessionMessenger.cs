using System.Collections.Concurrent;
using AgentCommunication.Host.Features.Delivery.Wake;
using AgentCommunication.Protocol.Agents;

namespace AgentCommunication.Host.Tests.Features.Delivery.Mocks;

/// <summary>Канали чатів у пам'яті: пам'ятають надіслане; закритий канал нічого не приймає.</summary>
internal sealed class FakeSessionMessenger : ISessionMessenger
{
    private readonly ConcurrentQueue<SentSignal> _sent = new();

    public IReadOnlyList<SentSignal> Sent => [.. _sent];
    public HashSet<string> ClosedAddresses { get; } = [];

    public ValueTask<bool> TrySendAsync(SessionLink link, string text, CancellationToken cancellationToken)
    {
        bool isOpen = ClosedAddresses.Contains(link.Address) is false;
        if (isOpen)
        {
            SentSignal signal = new() { Address = link.Address, Text = text };
            _sent.Enqueue(signal);
        }

        return ValueTask.FromResult(isOpen);
    }

    public ValueTask<bool> IsAliveAsync(SessionLink link, CancellationToken cancellationToken)
    {
        bool isOpen = ClosedAddresses.Contains(link.Address) is false;
        return ValueTask.FromResult(isOpen);
    }
}
