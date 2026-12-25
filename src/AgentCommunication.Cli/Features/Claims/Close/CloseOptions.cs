using AgentCommunication.Cli.Features.Shared.Arguments;
using AgentCommunication.Cli.Features.Shared.Sessions;
using AgentCommunication.Cli.Resources;

namespace AgentCommunication.Cli.Features.Claims.Close;

/// <summary>Параметри команди close: рівно один із двох видів закриття (X7).</summary>
internal static class CloseOptions
{
    public const string Done = "--done";
    public const string Withdrawn = "--withdrawn";

    public static ArgumentSchema Schema => new()
    {
        Options =
        [
            new() { Name = Done, Kind = OptionKind.Flag },
            new() { Name = Withdrawn, Kind = OptionKind.Flag },
            SessionOption.Definition,
        ],
        Positionals = [Texts.PositionalClaimId],
    };
}
