using AgentCommunication.Domain.Messages;

namespace AgentCommunication.Telegram.Messaging;

/// <summary>Готує текст: позначка агента рівно одна (A13, X11).</summary>
internal static class MarkedTextBuilder
{
    public static OutgoingMessage BuildMessage(OutgoingMessage message)
    {
        // Telegram сам обрізає краї; інакше надісланого тексту не впізнати в історії.
        string text = message.Text.ReplaceLineEndings("\n");
        string trimmed = text.Trim();
        bool isMarked = trimmed.StartsWith(AgentMark.Value, StringComparison.Ordinal);
        string prefix = isMarked ? string.Empty : $"{AgentMark.Value} ";

        int trimmedStart = text.Length - text.TrimStart().Length;
        int shift = prefix.Length - trimmedStart;
        IEnumerable<MessageSpan> spans = message.Spans.Select(x => x with { Offset = x.Offset + shift });

        return message with { Text = $"{prefix}{trimmed}", Spans = [.. spans] };
    }
}
