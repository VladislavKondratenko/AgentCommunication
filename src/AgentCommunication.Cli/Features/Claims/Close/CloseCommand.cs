using AgentCommunication.Cli.Features.Shared.Arguments;
using AgentCommunication.Cli.Features.Shared.Commands;
using AgentCommunication.Cli.Features.Shared.Guidance;
using AgentCommunication.Cli.Features.Shared.Sessions;
using AgentCommunication.Cli.Resources;
using AgentCommunication.Domain.Claims;
using AgentCommunication.Protocol.Agents;

namespace AgentCommunication.Cli.Features.Claims.Close;

internal sealed class CloseCommand : ICommand
{
    private readonly IArgumentParser _parser;
    private readonly ICloseArgumentsValidator _validator;
    private readonly IMessageIdParser _idParser;
    private readonly IAgentSessionProvider _sessionProvider;
    private readonly IAgentHost _host;

    public CloseCommand(
        IArgumentParser parser,
        ICloseArgumentsValidator validator,
        IMessageIdParser idParser,
        IAgentSessionProvider sessionProvider,
        IAgentHost host)
    {
        _parser = parser;
        _validator = validator;
        _idParser = idParser;
        _sessionProvider = sessionProvider;
        _host = host;
    }

    public string Name => CommandNames.Close;

    public async ValueTask<CommandResult> RunAsync(IReadOnlyList<string> arguments, CancellationToken cancellationToken)
    {
        ParsedArguments parsed = _parser.Parse(arguments, CloseOptions.Schema);
        _validator.Validate(parsed);
        long claimId = _idParser.Parse(parsed.Positionals[0]);
        bool isDone = parsed.HasOption(CloseOptions.Done);

        CloseClaimRequest request = new()
        {
            Session = _sessionProvider.GetSession(parsed),
            ClaimId = claimId,
            Kind = isDone ? ClaimClosingKind.Done : ClaimClosingKind.Withdrawn,
        };
        await _host.CloseClaimAsync(request, cancellationToken);
        string template = isDone ? Texts.CloseDone : Texts.CloseWithdrawn;

        return new() { ExitCode = ExitCodes.Success, Output = Texts.Format(template, claimId) };
    }
}
