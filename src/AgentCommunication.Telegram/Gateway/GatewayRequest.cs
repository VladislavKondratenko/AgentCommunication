using AgentCommunication.Domain.Connection;

namespace AgentCommunication.Telegram.Gateway;

/// <summary>Що потрібно, щоб створити одне з'єднання.</summary>
internal sealed record class GatewayRequest
{
    public required ApiKey Key { get; init; }
    /// <summary>Порожня сесія означає новий вхід.</summary>
    public required byte[] SavedSession { get; init; }
    public required Action<byte[]> SaveSession { get; init; }
    /// <summary>Чекає відповіді людини, блокуючи потік: інакше бібліотека питати не вміє.</summary>
    public required Func<LoginAnswerKind, string> RequestAnswer { get; init; }
}
