using AgentCommunication.Cli.Features.Shared.Arguments;
using AgentCommunication.Cli.Features.Shared.Sessions;

namespace AgentCommunication.Cli.Features.Orchestration;

/// <summary>Параметри команди orchestrator: заміна іншого оркестратора — лише явна (X44).</summary>
internal static class OrchestratorOptions
{
    public const string Replace = "--replace";

    public static readonly ArgumentSchema Schema = new()
    {
        Options = [new() { Name = Replace, Kind = OptionKind.Flag }, SessionOption.Definition],
    };
}
