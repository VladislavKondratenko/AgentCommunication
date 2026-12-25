using System.Text.Json;

namespace AgentCommunication.Protocol.Channel;

/// <summary>Запит до фонового процесу. Вміст може бути секретом (A10), тому запит ніколи не логується.</summary>
internal sealed record class ChannelRequest
{
    public required ProtocolMethod Method { get; init; }
    /// <summary>Мова того, хто питає: нею сервер пише помилки; невідома чи відсутня — англійська (X27).</summary>
    public string? Language { get; init; }
    public JsonElement? Payload { get; init; }
}
