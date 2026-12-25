using AgentCommunication.Cli.Features.Shared.Arguments;
using AgentCommunication.Cli.Features.Shared.Commands;
using AgentCommunication.Cli.Features.Shared.Guidance;
using AgentCommunication.Cli.Features.Shared.Sessions;
using AgentCommunication.Cli.Resources;
using AgentCommunication.Protocol.Agents;

namespace AgentCommunication.Cli.Features.Orchestration;

internal sealed class OrchestratorCommand : ICommand
{
    private readonly IArgumentParser _parser;
    private readonly IAgentSessionProvider _sessionProvider;
    private readonly IAgentHost _host;

    public OrchestratorCommand(IArgumentParser parser, IAgentSessionProvider sessionProvider, IAgentHost host)
    {
        _parser = parser;
        _sessionProvider = sessionProvider;
        _host = host;
    }

    public string Name => CommandNames.Orchestrator;

    public async ValueTask<CommandResult> RunAsync(IReadOnlyList<string> arguments, CancellationToken cancellationToken)
    {
        ParsedArguments parsed = _parser.Parse(arguments, OrchestratorOptions.Schema);
        OrchestratorRequest request = new()
        {
            Session = _sessionProvider.GetSession(parsed),
            IsReplacing = parsed.HasOption(OrchestratorOptions.Replace),
        };
        await _host.SetOrchestratorAsync(request, cancellationToken);

        return new() { ExitCode = ExitCodes.Success, Output = Texts.OrchestratorSet };
    }
}
