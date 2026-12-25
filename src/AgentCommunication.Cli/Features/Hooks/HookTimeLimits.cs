namespace AgentCommunication.Cli.Features.Hooks;

/// <summary>Скільки хук чекає фонового процесу: доки він працює, робота агента стоїть.</summary>
internal static class HookTimeLimits
{
    // Довше за підняття фонового процесу (10 с): на старті чату його ще може не бути.
    public static readonly TimeSpan SessionStart = TimeSpan.FromSeconds(15);

    // Процес чекає з'єднання з Telegram до 8 с; без межі повідомленням не лишилося б часу.
    public static readonly TimeSpan ClaimReading = TimeSpan.FromSeconds(6);

    // Від початку хука: навіть після довгого запуску процесу лишається запас на повідомлення.
    public static readonly TimeSpan ClaimReadingDeadline = TimeSpan.FromSeconds(12);

    // Холодного старту посеред роботи не чекаємо: повідомлення додасть наступний хук.
    public static readonly TimeSpan DuringWork = TimeSpan.FromSeconds(5);
}
