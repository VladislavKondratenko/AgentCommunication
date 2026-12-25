using AgentCommunication.Domain.Messages;

namespace AgentCommunication.Domain.Claims;

/// <summary>Відновлює заявки з історії групи; порядок вхідних повідомлень не впливає на результат (A6).</summary>
public interface IClaimHistoryReader
{
    public IReadOnlyList<Claim> Read(IReadOnlyList<GroupMessage> history, DateTimeOffset now);
}
