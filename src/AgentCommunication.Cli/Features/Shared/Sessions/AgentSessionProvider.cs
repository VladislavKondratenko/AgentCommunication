using AgentCommunication.Cli.Features.Shared.Arguments;
using AgentCommunication.Cli.Resources;
using AgentCommunication.Domain.Errors;
using AgentCommunication.Protocol.Agents;

namespace AgentCommunication.Cli.Features.Shared.Sessions;

internal sealed class AgentSessionProvider : IAgentSessionProvider
{
    // Claude Code задає її для Bash і PowerShell: https://code.claude.com/docs/en/env-vars.
    public const string SessionVariable = "CLAUDE_CODE_SESSION_ID";

    private readonly IProcessEnvironment _environment;
    private readonly ISessionIdValidator _validator;
    private readonly ISessionLinkProvider _linkProvider;

    public AgentSessionProvider(
        IProcessEnvironment environment,
        ISessionIdValidator validator,
        ISessionLinkProvider linkProvider)
    {
        _environment = environment;
        _validator = validator;
        _linkProvider = linkProvider;
    }

    public AgentSession GetSession(ParsedArguments arguments)
    {
        string? sessionId = arguments.FindValue(SessionOption.Name) ?? _environment.FindVariable(SessionVariable);
        if (string.IsNullOrEmpty(sessionId))
        {
            string message = Texts.Format(Texts.SessionUnknown, SessionOption.Name, SessionVariable);
            throw new DomainException(ErrorCode.InvalidInput, message);
        }

        _validator.Validate(sessionId);

        SessionLink? link = _linkProvider.FindLink();

        return new() { SessionId = sessionId, Folder = _environment.CurrentFolder, Link = link };
    }
}
