using AgentCommunication.Cli.Features.Shared.Arguments;
using AgentCommunication.Cli.Features.Shared.Sessions;
using AgentCommunication.Cli.Resources;

namespace AgentCommunication.Cli.Features.Messages.Reply;

/// <summary>Параметри команди reply: --agreed позначає заключне підтвердження домовленості (X60).</summary>
internal static class ReplyOptions
{
    public const string Agreed = "--agreed";

    // Властивість, а не поле: назви позиційних аргументів залежать від мови на мить виклику.
    public static ArgumentSchema Schema => new()
    {
        Options = [new() { Name = Agreed, Kind = OptionKind.Flag }, SessionOption.Definition],
        Positionals = [Texts.PositionalMessageId, Texts.PositionalReplyText],
    };
}
