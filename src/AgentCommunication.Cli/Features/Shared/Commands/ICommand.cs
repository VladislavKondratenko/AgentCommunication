namespace AgentCommunication.Cli.Features.Shared.Commands;

/// <summary>Команда термінала; назва — перше слово після agentcomm.</summary>
internal interface ICommand
{
    public string Name { get; }
    public ValueTask<CommandResult> RunAsync(IReadOnlyList<string> arguments, CancellationToken cancellationToken);
}
