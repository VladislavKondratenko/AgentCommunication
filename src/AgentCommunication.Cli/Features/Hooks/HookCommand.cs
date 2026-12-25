using AgentCommunication.Cli.Features.Hooks.Contract;
using AgentCommunication.Cli.Features.Shared.Commands;
using AgentCommunication.Cli.Features.Shared.Guidance;
using AgentCommunication.Cli.Resources;
using AgentCommunication.Domain.Errors;

namespace AgentCommunication.Cli.Features.Hooks;

internal sealed class HookCommand : ICommand
{
    private readonly IEnumerable<IHook> _hooks;
    private readonly IStandardInput _standardInput;
    private readonly IHookJson _json;
    private readonly IFailureWarningBuilder _warningBuilder;
    private readonly TimeProvider _timeProvider;

    public HookCommand(
        IEnumerable<IHook> hooks,
        IStandardInput standardInput,
        IHookJson json,
        IFailureWarningBuilder warningBuilder,
        TimeProvider timeProvider)
    {
        _hooks = hooks;
        _standardInput = standardInput;
        _json = json;
        _warningBuilder = warningBuilder;
        _timeProvider = timeProvider;
    }

    public string Name => CommandNames.Hook;

    public async ValueTask<CommandResult> RunAsync(IReadOnlyList<string> arguments, CancellationToken cancellationToken)
    {
        IHook hook = FindHook(arguments);
        using CancellationTokenSource timeLimit = new(hook.TimeLimit, _timeProvider);
        using CancellationTokenSource linked =
            CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeLimit.Token);

        string json = await _standardInput.ReadAllAsync(linked.Token);
        HookInput input = _json.Parse(json);
        string? context = await FindContextAsync(hook, input, linked.Token);
        string output = context is null ? string.Empty : BuildOutput(hook.EventName, context);

        return new() { ExitCode = ExitCodes.Success, Output = output };
    }

    private async ValueTask<string?> FindContextAsync(IHook hook, HookInput input, CancellationToken cancellationToken)
    {
        try
        {
            return await hook.FindContextAsync(input, cancellationToken);
        }
        catch (Exception exception) when (hook.IsFailureReported)
        {
            string? warning = _warningBuilder.FindWarning(exception, input.SessionId);
            if (warning is null)
            {
                throw;
            }

            return warning;
        }
    }

    private IHook FindHook(IReadOnlyList<string> arguments)
    {
        IHook? hook = arguments is [string name] ? _hooks.SingleOrDefault(x => x.Name == name) : null;

        return hook ?? throw new DomainException(ErrorCode.InvalidInput, Texts.HookUnknown);
    }

    private string BuildOutput(string eventName, string context)
    {
        HookOutput output = new()
        {
            HookSpecificOutput = new() { HookEventName = eventName, AdditionalContext = context },
        };

        return _json.Serialize(output);
    }
}
