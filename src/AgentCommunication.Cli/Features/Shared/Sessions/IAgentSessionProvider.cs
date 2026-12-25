using AgentCommunication.Cli.Features.Shared.Arguments;
using AgentCommunication.Protocol.Agents;

namespace AgentCommunication.Cli.Features.Shared.Sessions;

/// <summary>Визначає чат, від імені якого працює команда: параметр --session, інакше змінна середовища Claude Code.</summary>
internal interface IAgentSessionProvider
{
    public AgentSession GetSession(ParsedArguments arguments);
}
