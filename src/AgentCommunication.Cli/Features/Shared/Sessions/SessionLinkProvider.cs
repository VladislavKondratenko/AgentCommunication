using AgentCommunication.Protocol.Agents;

namespace AgentCommunication.Cli.Features.Shared.Sessions;

internal sealed class SessionLinkProvider : ISessionLinkProvider
{
    private readonly IProcessEnvironment _environment;

    public SessionLinkProvider(IProcessEnvironment environment)
    {
        _environment = environment;
    }

    public SessionLink? FindLink()
    {
        string? address = _environment.FindVariable(SessionLink.AddressVariable);
        string? token = _environment.FindVariable(SessionLink.TokenVariable);
        if (string.IsNullOrEmpty(address) || string.IsNullOrEmpty(token))
        {
            return null;
        }

        return new() { Address = address, Token = token };
    }
}
