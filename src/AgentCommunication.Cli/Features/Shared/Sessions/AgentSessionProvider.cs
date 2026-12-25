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

    public AgentSessionProvider(IProcessEnvironment environment, ISessionIdValidator validator)
    {
        _environment = environment;
        _validator = validator;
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

        return new() { SessionId = sessionId, Folder = _environment.CurrentFolder };
    }
}
