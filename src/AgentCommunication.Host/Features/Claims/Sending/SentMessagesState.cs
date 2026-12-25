using AgentCommunication.Host.Features.Claims.Storage;

namespace AgentCommunication.Host.Features.Claims.Sending;

/// <summary>Вміст файлу надісланих повідомлень.</summary>
internal sealed record class SentMessagesState : IStoredState
{
    public static string FileName => "sent-messages.json";

    public IReadOnlyList<SentMessage> Messages { get; init; } = [];
}
