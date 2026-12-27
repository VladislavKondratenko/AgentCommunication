using AgentCommunication.Domain.Messages;
using AgentCommunication.Host.Features.Claims.Sending;

namespace AgentCommunication.Host.Features.Delivery.Questions;

/// <summary>Запитання чату, на яке власник ще може відповісти реакцією (X63).</summary>
internal sealed record class OpenQuestion
{
    /// <summary>Який чат питав.</summary>
    public required SentMessage Source { get; init; }
    public required GroupMessage Message { get; init; }
    /// <summary>Строк минув: це останнє читання, після успішного запитання закривається назавжди.</summary>
    public required bool IsExpired { get; init; }
}
