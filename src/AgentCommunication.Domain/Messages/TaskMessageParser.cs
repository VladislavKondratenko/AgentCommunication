namespace AgentCommunication.Domain.Messages;

internal sealed class TaskMessageParser : ITaskMessageParser
{
    private const string TaskTag = "#задача";
    private const char TagWordConnector = '_';
    private const char TagSeparator = ':';

    public TaskMessage? Parse(GroupMessage message)
    {
        // Тег має стояти на початку, тож повідомлення з позначкою агента задачею не стане (X11).
        string text = message.Text.Trim();
        if (text.StartsWith(TaskTag, StringComparison.OrdinalIgnoreCase) is false)
        {
            return null;
        }

        string rest = text[TaskTag.Length..];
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

    // «#задача2» чи «#задача_стара» — інші теги Telegram.
    private static bool IsTagContinued(string rest)
    {
        return char.IsLetterOrDigit(rest[0]) || rest[0] == TagWordConnector;
    }
}
