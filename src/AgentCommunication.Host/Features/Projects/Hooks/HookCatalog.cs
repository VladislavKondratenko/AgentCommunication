namespace AgentCommunication.Host.Features.Projects.Hooks;

/// <summary>
/// Хуки, які утиліта ставить у репозиторій (X28); назви команд — договір із Cli. Подій, що можуть зупинити агента
/// (PreToolUse, Stop), тут немає навмисно: утиліта лише передає повідомлення (X29).
/// </summary>
internal static class HookCatalog
{
    public const string CommandGroup = "hook";

    public static IReadOnlyList<HookDefinition> Definitions { get; } =
    [
        new() { EventName = "SessionStart", CommandName = "session-start" },
        new() { EventName = "UserPromptSubmit", CommandName = "prompt" },
        new() { EventName = "PostToolUse", CommandName = "post-edit", Matcher = "Edit|Write|NotebookEdit" },
    ];
}
