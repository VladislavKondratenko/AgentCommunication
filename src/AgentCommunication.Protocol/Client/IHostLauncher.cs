namespace AgentCommunication.Protocol.Client;

/// <summary>Запуск фонового процесу, що переживе клієнта.</summary>
internal interface IHostLauncher
{
    public void Launch();
}
