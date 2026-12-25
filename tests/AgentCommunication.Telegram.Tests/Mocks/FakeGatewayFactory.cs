using System.Collections.Concurrent;
using AgentCommunication.Telegram.Gateway;

namespace AgentCommunication.Telegram.Tests.Mocks;

/// <summary>Віддає з'єднання за чергою; сесію «зберігає» одразу, як бібліотека.</summary>
internal sealed class FakeGatewayFactory : ITelegramGatewayFactory
{
    private readonly Queue<Func<GatewayRequest, FakeGateway>> _builders;

    public FakeGatewayFactory(params Func<GatewayRequest, FakeGateway>[] builders)
    {
        _builders = new(builders);
    }

    public static byte[] SavedSession { get; } = [7, 7, 7];

    public ConcurrentQueue<GatewayRequest> Requests { get; } = new();

    public ITelegramGateway Create(GatewayRequest request)
    {
        Requests.Enqueue(request);
        request.SaveSession(SavedSession);
        return _builders.Count > 0 ? _builders.Dequeue()(request) : new();
    }
}
