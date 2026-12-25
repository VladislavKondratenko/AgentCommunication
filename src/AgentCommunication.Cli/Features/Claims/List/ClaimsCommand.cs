using AgentCommunication.Cli.Features.Shared.Arguments;
using AgentCommunication.Cli.Features.Shared.Claims;
using AgentCommunication.Cli.Features.Shared.Commands;
using AgentCommunication.Cli.Features.Shared.Guidance;
using AgentCommunication.Cli.Features.Shared.Sessions;
using AgentCommunication.Cli.Resources;
using AgentCommunication.Domain.Claims;
using AgentCommunication.Protocol.Agents;

namespace AgentCommunication.Cli.Features.Claims.List;

internal sealed class ClaimsCommand : ICommand
{
    private const char LineBreak = '\n';

    private static readonly ArgumentSchema Schema = new() { Options = [SessionOption.Definition] };

    private readonly IArgumentParser _parser;
    private readonly IAgentSessionProvider _sessionProvider;
    private readonly IAgentHost _host;
    private readonly IClaimFormatter _formatter;

    public ClaimsCommand(
        IArgumentParser parser, IAgentSessionProvider sessionProvider, IAgentHost host, IClaimFormatter formatter)
    {
        _parser = parser;
        _sessionProvider = sessionProvider;
        _host = host;
        _formatter = formatter;
    }

    public string Name => CommandNames.Claims;

    public async ValueTask<CommandResult> RunAsync(IReadOnlyList<string> arguments, CancellationToken cancellationToken)
    {
        ParsedArguments parsed = _parser.Parse(arguments, Schema);
        AgentSession session = _sessionProvider.GetSession(parsed);

        IReadOnlyList<Claim> claims = await _host.GetActiveClaimsAsync(session, cancellationToken);
        IEnumerable<string> lines = claims.OrderBy(x => x.Id).Select(_formatter.FormatClaim);
        string output = claims.Count == 0 ? Texts.ClaimsEmpty : string.Join(LineBreak, lines);

        return new() { ExitCode = ExitCodes.Success, Output = output };
    }
}
