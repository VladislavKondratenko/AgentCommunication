namespace AgentCommunication.Cli.Features.Hooks;

/// <summary>Скільки хук чекає фонового процесу: доки він працює, робота агента стоїть.</summary>
internal static class HookTimeLimits
{
    // Довше за підняття фонового процесу (10 с): на старті чату його ще може не бути.
    public static readonly TimeSpan SessionStart = TimeSpan.FromSeconds(15);

    // Холодного старту посеред роботи не чекаємо: повідомлення додасть наступний хук.
    public static readonly TimeSpan DuringWork = TimeSpan.FromSeconds(5);
}
