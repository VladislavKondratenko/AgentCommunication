using AgentCommunication.Protocol.Agents;

namespace AgentCommunication.Cli.Features.Shared.Sessions;

/// <summary>Знаходить канал, яким фоновий процес може розбудити цей чат (X43); без нього — null.</summary>
internal interface ISessionLinkProvider
{
    public SessionLink? FindLink();
}
