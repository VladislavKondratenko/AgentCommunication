using AgentCommunication.Cli.Features.Shared.Commands;

namespace AgentCommunication.Cli;

/// <summary>Програма без прив'язки до консолі: знаходить команду й перетворює винятки на коди виходу (A8).</summary>
internal interface ICliApplication
{
    public ValueTask<CommandResult> RunAsync(IReadOnlyList<string> arguments, CancellationToken cancellationToken);
}
