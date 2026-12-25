namespace AgentCommunication.Cli.Features.Shared.Arguments;

/// <summary>Параметр, який розуміє команда.</summary>
internal sealed record class OptionDefinition
{
    public required string Name { get; init; }
    public required OptionKind Kind { get; init; }
    public bool IsRequired { get; init; }
}
