using System.Text.Json;

namespace AgentCommunication.Protocol.Channel;

/// <summary>Відповідь фонового процесу: результат або помилка. Може містити QR-посилання, тому не логується (A15).</summary>
internal sealed record class ChannelResponse
{
    public JsonElement? Payload { get; init; }
    public ChannelError? Error { get; init; }
}
