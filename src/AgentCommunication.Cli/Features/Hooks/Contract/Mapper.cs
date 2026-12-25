using AgentCommunication.Protocol.Agents;

namespace AgentCommunication.Cli.Features.Hooks.Contract;

internal static class Mapper
{
    public static AgentSession MapToAgentSession(this HookInput input, SessionLink? link)
    {
        return new() { SessionId = input.SessionId, Folder = input.Cwd, Link = link };
    }
}
