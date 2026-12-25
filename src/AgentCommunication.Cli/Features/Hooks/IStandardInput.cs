namespace AgentCommunication.Cli.Features.Hooks;

/// <summary>Стандартний ввід процесу.</summary>
internal interface IStandardInput
{
    public ValueTask<string> ReadAllAsync(CancellationToken cancellationToken);
}
