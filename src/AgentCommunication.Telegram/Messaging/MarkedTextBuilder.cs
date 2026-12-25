using AgentCommunication.Domain.Messages;

namespace AgentCommunication.Telegram.Messaging;

/// <summary>Готує текст: позначка агента рівно одна (A13, X11).</summary>
internal static class MarkedTextBuilder
{
    public static string BuildText(string text)
    {
        // Telegram сам обрізає краї; інакше надісланого тексту не впізнати в історії.
        string trimmed = text.ReplaceLineEndings("\n").Trim();
        bool isMarked = trimmed.StartsWith(AgentMark.Value, StringComparison.Ordinal);
        return isMarked ? trimmed : $"{AgentMark.Value} {trimmed}";
    }
}
