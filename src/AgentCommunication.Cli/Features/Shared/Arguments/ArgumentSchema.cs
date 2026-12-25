namespace AgentCommunication.Cli.Features.Shared.Arguments;

/// <summary>Що приймає команда: параметри й обов'язкові позиційні значення за порядком.</summary>
internal sealed record class ArgumentSchema
{
    public IReadOnlyList<OptionDefinition> Options { get; init; } = [];
    public IReadOnlyList<string> Positionals { get; init; } = [];
}
