using AgentCommunication.Cli.Features.Shared.Arguments;
using AgentCommunication.Cli.Features.Shared.Sessions;

namespace AgentCommunication.Cli.Features.Images.Send;

/// <summary>Параметри команди send-image: файл і підпис обов'язкові (X53).</summary>
internal static class SendImageOptions
{
    public const string File = "--file";
    public const string Caption = "--caption";
    public const string ReplyTo = "--reply-to";

    public static ArgumentSchema Schema => new()
    {
        Options =
        [
            new() { Name = File, Kind = OptionKind.Single, IsRequired = true },
            new() { Name = Caption, Kind = OptionKind.Single, IsRequired = true },
            new() { Name = ReplyTo, Kind = OptionKind.Single },
            SessionOption.Definition,
        ],
    };
}
