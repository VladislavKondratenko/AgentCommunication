using AgentCommunication.Cli.Features.Shared.Arguments;
using AgentCommunication.Cli.Features.Shared.Sessions;

namespace AgentCommunication.Cli.Features.Claims.Submit;

/// <summary>Параметри команди claim (X7).</summary>
internal static class ClaimOptions
{
    public const string Summary = "--summary";
    public const string Context = "--context";
    public const string Zone = "--zone";
    public const string Branch = "--branch";
    public const string Contract = "--contract";
    public const string Decision = "--decision";
    public const string Roadmap = "--roadmap";

    public static readonly ArgumentSchema Schema = new()
    {
        Options =
        [
            new() { Name = Summary, Kind = OptionKind.Single, IsRequired = true },
            new() { Name = Context, Kind = OptionKind.Single },
            new() { Name = Zone, Kind = OptionKind.Repeatable, IsRequired = true },
            new() { Name = Branch, Kind = OptionKind.Single, IsRequired = true },
            new() { Name = Contract, Kind = OptionKind.Repeatable },
            new() { Name = Decision, Kind = OptionKind.Repeatable },
            new() { Name = Roadmap, Kind = OptionKind.Repeatable },
            SessionOption.Definition,
        ],
    };
}
