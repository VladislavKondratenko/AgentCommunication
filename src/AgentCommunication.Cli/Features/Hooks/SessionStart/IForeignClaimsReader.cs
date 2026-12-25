using AgentCommunication.Protocol.Agents;

namespace AgentCommunication.Cli.Features.Hooks.SessionStart;

/// <summary>
/// Читає чужі чинні заявки для чату, що починається (X45); null — їх немає. Збій читання стає порадою перевірити самому,
/// а не винятком; назовні йдуть лише ProjectNotFound і HostUnavailable.
/// </summary>
internal interface IForeignClaimsReader
{
    public ValueTask<string?> FindTextAsync(AgentSession session, CancellationToken cancellationToken);
}
