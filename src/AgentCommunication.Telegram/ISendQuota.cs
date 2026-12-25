namespace AgentCommunication.Telegram;

/// <summary>Ліміт і пауза; відмова — DomainException. Реалізує фоновий процес.</summary>
public interface ISendQuota
{
    public ValueTask CheckAndAddAsync(long groupId, CancellationToken cancellationToken);
}
