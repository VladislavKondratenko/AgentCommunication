using System.Threading.Channels;

namespace AgentCommunication.Telegram.Gateway;

/// <summary>Черга сигналів одного з'єднання: зберігає порядок, у якому їх надіслав Telegram.</summary>
internal sealed class SignalQueue
{
    private readonly Channel<GatewaySignal> _signals = Channel.CreateUnbounded<GatewaySignal>();

    public void AddSignal(GatewaySignal signal)
    {
        _signals.Writer.TryWrite(signal);
    }

    public void CloseWith(GatewayException reason)
    {
        _signals.Writer.TryComplete(reason);
    }

    public IAsyncEnumerable<GatewaySignal> ReadAllAsync(CancellationToken cancellationToken) =>
        _signals.Reader.ReadAllAsync(cancellationToken);
}
