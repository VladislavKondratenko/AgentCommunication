namespace AgentCommunication.Cli.Features.Shared.Arguments;

/// <summary>Скільки значень приймає параметр команди.</summary>
internal enum OptionKind
{
    None = 0,
    Flag = 1,
    Single = 2,
    Repeatable = 3,
}
