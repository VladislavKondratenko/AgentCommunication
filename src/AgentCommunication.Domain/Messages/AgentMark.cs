namespace AgentCommunication.Domain.Messages;

/// <summary>Позначка повідомлень, написаних агентом. Додає її лише межа з Telegram (A13).</summary>
public static class AgentMark
{
    public const string Value = "🤖";

    /// <summary>Чи написав це агент; решта повідомлень групи — людські.</summary>
    public static bool IsMarked(string text)
    {
        return text.TrimStart().StartsWith(Value, StringComparison.Ordinal);
    }
}
