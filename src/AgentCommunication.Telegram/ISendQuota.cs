namespace AgentCommunication.Telegram;

/// <summary>Ліміт і пауза; відмова — DomainException. Реалізує фоновий процес.</summary>
public interface ISendQuota
{
    /// <summary>Лише питає, нічого не рахує: щоб не передавати байтів, які однаково не надішлються.</summary>
    public void CheckCanSend(long groupId);
    public ValueTask CheckAndAddAsync(long groupId, CancellationToken cancellationToken);
}
