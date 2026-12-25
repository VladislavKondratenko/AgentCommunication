using AgentCommunication.Protocol.Agents;

namespace AgentCommunication.Cli.Features.Shared.Sessions;

internal sealed class SessionLinkProvider : ISessionLinkProvider
{
    // Claude Code задає їх процесам чату: https://code.claude.com/docs/en/env-vars.
    public const string AddressVariable = "CLAUDE_CODE_MESSAGING_SOCKET";
    public const string TokenVariable = "CLAUDE_CODE_MESSAGING_TOKEN";

    private readonly IProcessEnvironment _environment;

    public SessionLinkProvider(IProcessEnvironment environment)
    {
        _environment = environment;
    }

    public SessionLink? FindLink()
    {
        string? address = _environment.FindVariable(AddressVariable);
        string? token = _environment.FindVariable(TokenVariable);
        if (string.IsNullOrEmpty(address) || string.IsNullOrEmpty(token))
        {
            return null;
        }

        return new() { Address = address, Token = token };
    }
}
