using System.IO.Pipes;

namespace AgentCommunication.Protocol.Server;

/// <summary>Створює слухача каналу, доступного лише поточному користувачеві.</summary>
internal interface IListenerFactory
{
    public NamedPipeServerStream CreateListener();
}
