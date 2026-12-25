namespace AgentCommunication.Cli.Features.Shared.Arguments;

/// <summary>Розбирає аргументи за схемою команди; порушення — DomainException з InvalidInput.</summary>
internal interface IArgumentParser
{
    public ParsedArguments Parse(IReadOnlyList<string> arguments, ArgumentSchema schema);
}
