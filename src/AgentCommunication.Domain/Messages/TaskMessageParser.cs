namespace AgentCommunication.Domain.Messages;

internal sealed class TaskMessageParser : ITaskMessageParser
{
    private const char TagWordConnector = '_';
    private const char TagSeparator = ':';

    // Обидва слова діють завжди: мова вікна в людини й мова її телефона можуть різнитися (X35).
    private static readonly string[] TaskTags = ["#task", "#задача"];

    public TaskMessage? Parse(GroupMessage message)
    {
        // Тег має стояти на початку, тож повідомлення з позначкою агента задачею не стане (X11).
        string text = message.Text.Trim();
        string? tag = TaskTags.FirstOrDefault(x => text.StartsWith(x, StringComparison.OrdinalIgnoreCase));
        if (tag is null)
        {
            return null;
        }

        string rest = text[tag.Length..];
        string taskText = rest.TrimStart().TrimStart(TagSeparator).TrimStart();
        if (taskText.Length == 0 || IsTagContinued(rest))
        {
            return null;
        }

        return new()
        {
            Source = message,
            Text = taskText,
        };
    }

    // «#tasks», «#задача2» чи «#задача_стара» — інші теги Telegram.
    private static bool IsTagContinued(string rest)
    {
        return char.IsLetterOrDigit(rest[0]) || rest[0] == TagWordConnector;
    }
}
