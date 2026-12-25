namespace AgentCommunication.Telegram;

/// <summary>Білий список; порожній означає «нічого не дозволено» (A10). Реалізує фоновий процес.</summary>
public interface IGroupWhitelist
{
    public bool IsAllowed(long groupId);
}
