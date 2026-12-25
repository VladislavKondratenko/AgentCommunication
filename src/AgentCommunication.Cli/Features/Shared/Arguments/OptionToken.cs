namespace AgentCommunication.Cli.Features.Shared.Arguments;

/// <summary>Параметр командного рядка до читання значення; InlineValue — з форми «--name=value».</summary>
internal sealed record class OptionToken
{
    public required OptionDefinition Definition { get; init; }
    public string? InlineValue { get; init; }
}
