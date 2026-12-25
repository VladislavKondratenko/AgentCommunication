using AgentCommunication.Cli.Features.Shared.Arguments;

namespace AgentCommunication.Cli.Features.Shared.Sessions;

/// <summary>Параметр --session, спільний для всіх команд агента.</summary>
internal static class SessionOption
{
    public const string Name = "--session";

    public static readonly OptionDefinition Definition = new() { Name = Name, Kind = OptionKind.Single };
}
