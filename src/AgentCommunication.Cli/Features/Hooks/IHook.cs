using AgentCommunication.Cli.Features.Hooks.Contract;

namespace AgentCommunication.Cli.Features.Hooks;

/// <summary>Один хук Claude Code: складає контекст для агента; null означає мовчання.</summary>
internal interface IHook
{
    public string Name { get; }
    public string EventName { get; }
    public TimeSpan TimeLimit { get; }

    /// <summary>Чи казати агентові, що утиліта не працює: посеред роботи це лише відволікало б.</summary>
    public bool IsFailureReported { get; }

    public ValueTask<string?> FindContextAsync(HookInput input, CancellationToken cancellationToken);
}
