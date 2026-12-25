using AgentCommunication.Cli.Features.Shared.Arguments;
using AgentCommunication.Cli.Features.Shared.Commands;
using AgentCommunication.Cli.Features.Shared.Guidance;
using AgentCommunication.Cli.Features.Shared.Sessions;
using AgentCommunication.Domain.Claims;
using AgentCommunication.Protocol.Agents;

namespace AgentCommunication.Cli.Features.Claims.Submit;

internal sealed class ClaimCommand : ICommand
{
    private readonly IArgumentParser _parser;
    private readonly IAgentSessionProvider _sessionProvider;
    private readonly IClaimDetailsValidator _validator;
    private readonly IAgentHost _host;
    private readonly ISubmitResultFormatter _formatter;

    public ClaimCommand(
        IArgumentParser parser,
        IAgentSessionProvider sessionProvider,
        IClaimDetailsValidator validator,
        IAgentHost host,
        ISubmitResultFormatter formatter)
    {
        _parser = parser;
        _sessionProvider = sessionProvider;
        _validator = validator;
        _host = host;
        _formatter = formatter;
    }

    public string Name => CommandNames.Claim;

    public async ValueTask<CommandResult> RunAsync(IReadOnlyList<string> arguments, CancellationToken cancellationToken)
    {
        ParsedArguments parsed = _parser.Parse(arguments, ClaimOptions.Schema);
        AgentSession session = _sessionProvider.GetSession(parsed);
        ClaimDetails details = parsed.MapToClaimDetails();
        _validator.Validate(details);

        SubmitClaimRequest request = new() { Session = session, Details = details };
        SubmitClaimResult result = await _host.SubmitClaimAsync(request, cancellationToken);
        string output = _formatter.FormatResult(result, session.SessionId);

        return new() { ExitCode = ExitCodes.Success, Output = output };
    }
}
